from __future__ import annotations

import argparse
import json
import logging
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from typing import Any

from .contracts import RequestValidationError, parse_generation_request
from .engine import (
    EngineBusyError,
    InvalidGeneratedImageError,
    PlaceholderWeaponEngine,
    WeaponImageEngine,
)
from .engine_factory import create_engine

MAXIMUM_REQUEST_BYTES = 64 * 1024


def create_server(host: str, port: int, engine: WeaponImageEngine | None = None) -> ThreadingHTTPServer:
    selected_engine = engine or PlaceholderWeaponEngine()

    class Handler(WeaponAiRequestHandler):
        image_engine = selected_engine

    return ThreadingHTTPServer((host, port), Handler)


class WeaponAiRequestHandler(BaseHTTPRequestHandler):
    image_engine: WeaponImageEngine = PlaceholderWeaponEngine()
    server_version = "WeaponAiWorker/1"

    def do_GET(self) -> None:
        if self.path != "/health":
            self._write_error(404, "not_found")
            return
        self._write_json(
            200,
            {
                "status": "ready",
                "provider": self.image_engine.provider_name,
                "model": self.image_engine.model_name,
            },
        )

    def do_POST(self) -> None:
        if self.path != "/v1/weapons/generate":
            self._write_error(404, "not_found")
            return
        try:
            content_type = self.headers.get_content_type()
            content_length = int(self.headers.get("Content-Length", "-1"))
            if content_type != "application/json" or not 0 < content_length <= MAXIMUM_REQUEST_BYTES:
                raise RequestValidationError("Invalid request envelope.")
            raw = self.rfile.read(content_length)
            payload: Any = json.loads(raw.decode("utf-8"))
            request = parse_generation_request(payload)
        except (RequestValidationError, UnicodeDecodeError, json.JSONDecodeError, ValueError):
            self._write_error(400, "invalid_request")
            return

        try:
            image = self.image_engine.generate(request)
        except EngineBusyError:
            logging.warning("Weapon generation rejected because the engine is busy")
            self._write_error(503, "engine_busy")
            return
        except InvalidGeneratedImageError as exception:
            logging.warning("Weapon image rejected by quality checks: %s", exception)
            self._write_error(422, "invalid_output")
            return
        except Exception:
            logging.exception("Weapon generation failed")
            self._write_error(500, "generation_failed")
            return

        self.send_response(200)
        self.send_header("Content-Type", "image/png")
        self.send_header("Content-Length", str(len(image.png_bytes)))
        self.send_header("X-Weapon-Provider", image.provider)
        self.send_header("X-Weapon-Model", image.model)
        self.send_header("X-Weapon-Request-Id", image.provider_request_id)
        if image.variation_seed is not None:
            self.send_header("X-Weapon-Seed", str(image.variation_seed))
        self.send_header("X-Weapon-Attempts", str(image.attempt_count))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(image.png_bytes)

    def log_message(self, format: str, *args: object) -> None:
        logging.info("%s - %s", self.address_string(), format % args)

    def _write_error(self, status: int, code: str) -> None:
        self._write_json(status, {"error": code})

    def _write_json(self, status: int, payload: dict[str, str]) -> None:
        body = json.dumps(payload, separators=(",", ":")).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)


def main() -> None:
    parser = argparse.ArgumentParser(description="Local weapon image generation worker")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--engine", choices=("placeholder", "sdxl"), default="placeholder")
    parser.add_argument("--lora", type=Path)
    parser.add_argument("--lora-scale", type=float, default=1.0)
    parser.add_argument("--save-rejected-to", type=Path)
    parser.add_argument("--candidate-attempts", type=int, default=4)
    arguments = parser.parse_args()
    if arguments.lora is not None and arguments.engine != "sdxl":
        parser.error("--lora requires --engine sdxl")
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(message)s")
    engine = create_engine(
        arguments.engine,
        lora_directory=arguments.lora,
        lora_scale=arguments.lora_scale,
        rejected_output_directory=arguments.save_rejected_to,
        candidate_attempts=arguments.candidate_attempts,
    )
    logging.info("Loading %s before accepting requests", engine.model_name)
    engine.load()
    server = create_server("127.0.0.1", arguments.port, engine)
    logging.info("Weapon AI worker listening on http://127.0.0.1:%s", arguments.port)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()
