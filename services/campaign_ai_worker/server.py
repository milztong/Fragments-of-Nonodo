from __future__ import annotations

import argparse
import json
import logging
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from typing import Any

from .contracts import ContractError, parse_request
from .engine import (
    CampaignEngine,
    InvalidModelOutputError,
    ModelUnavailableError,
    OllamaCampaignEngine,
    TemplateCampaignEngine,
    build_response,
)

MAXIMUM_REQUEST_BYTES = 256 * 1024


def create_server(host: str, port: int, engine: CampaignEngine | None = None) -> ThreadingHTTPServer:
    selected_engine = engine or TemplateCampaignEngine()

    class Handler(CampaignAiRequestHandler):
        campaign_engine = selected_engine

    return ThreadingHTTPServer((host, port), Handler)


class CampaignAiRequestHandler(BaseHTTPRequestHandler):
    campaign_engine: CampaignEngine = TemplateCampaignEngine()
    server_version = "CampaignAiWorker/1"

    def do_GET(self) -> None:
        if self.path != "/health":
            self._write_error(404, "not_found")
            return
        self._write_json(200, {
            "status": "ready",
            "provider": self.campaign_engine.provider_name,
            "model": self.campaign_engine.model_name,
        })

    def do_POST(self) -> None:
        repair = self.path == "/v1/campaigns/repair"
        if self.path not in {"/v1/campaigns/generate", "/v1/campaigns/repair"}:
            self._write_error(404, "not_found")
            return
        try:
            content_length = int(self.headers.get("Content-Length", "-1"))
            if self.headers.get_content_type() != "application/json" or not 0 < content_length <= MAXIMUM_REQUEST_BYTES:
                raise ContractError("Invalid request envelope.")
            payload: Any = json.loads(self.rfile.read(content_length).decode("utf-8"))
            request = parse_request(payload, repair=repair)
        except (ContractError, UnicodeDecodeError, json.JSONDecodeError, ValueError):
            self._write_error(400, "invalid_request")
            return

        try:
            response = build_response(self.campaign_engine, request, repair=repair)
        except ModelUnavailableError:
            self._write_error(503, "model_unavailable")
            return
        except InvalidModelOutputError:
            self._write_error(422, "invalid_output")
            return
        except Exception:
            logging.exception("Campaign generation failed")
            self._write_error(500, "generation_failed")
            return
        self._write_json(200, response)

    def log_message(self, format: str, *args: object) -> None:
        logging.info("%s - %s", self.address_string(), format % args)

    def _write_error(self, status: int, code: str) -> None:
        self._write_json(status, {"error": code})

    def _write_json(self, status: int, payload: dict[str, object]) -> None:
        body = json.dumps(payload, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)


def main() -> None:
    parser = argparse.ArgumentParser(description="Local campaign generation worker")
    parser.add_argument("--port", type=int, default=8766)
    parser.add_argument("--engine", choices=("template", "ollama"), default="template")
    parser.add_argument("--model", default="qwen3:4b")
    parser.add_argument("--ollama-endpoint", default="http://127.0.0.1:11434")
    arguments = parser.parse_args()
    engine: CampaignEngine = (
        OllamaCampaignEngine(arguments.model, arguments.ollama_endpoint)
        if arguments.engine == "ollama"
        else TemplateCampaignEngine()
    )
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(message)s")
    server = create_server("127.0.0.1", arguments.port, engine)
    logging.info("Campaign AI worker listening on http://127.0.0.1:%s", arguments.port)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
