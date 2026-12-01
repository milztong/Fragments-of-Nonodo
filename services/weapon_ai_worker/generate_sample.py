from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
from time import perf_counter
from typing import Any

from .contracts import parse_generation_request
from .engine_factory import create_engine


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate one reproducible weapon sample")
    parser.add_argument("request", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--engine", choices=("placeholder", "sdxl"), default="sdxl")
    parser.add_argument("--lora", type=Path)
    parser.add_argument("--lora-scale", type=float, default=1.0)
    parser.add_argument("--save-rejected-to", type=Path)
    parser.add_argument("--candidate-attempts", type=int, default=4)
    arguments = parser.parse_args()
    if arguments.lora is not None and arguments.engine != "sdxl":
        parser.error("--lora requires --engine sdxl")

    payload: Any = json.loads(arguments.request.read_text(encoding="utf-8"))
    request = parse_generation_request(payload)
    engine = create_engine(
        arguments.engine,
        lora_directory=arguments.lora,
        lora_scale=arguments.lora_scale,
        rejected_output_directory=arguments.save_rejected_to,
        candidate_attempts=arguments.candidate_attempts,
    )
    started = perf_counter()
    image = engine.generate(request)
    elapsed_seconds = perf_counter() - started

    arguments.output.mkdir(parents=True, exist_ok=True)
    image_path = arguments.output / f"{request.request_id}.png"
    metadata_path = arguments.output / f"{request.request_id}.metadata.json"
    image_path.write_bytes(image.png_bytes)
    metadata_path.write_text(
        json.dumps(
            {
                "formatVersion": 1,
                "requestId": request.request_id,
                "providerRequestId": image.provider_request_id,
                "provider": image.provider,
                "model": image.model,
                "prompt": image.prompt,
                "variationSeed": image.variation_seed,
                "attemptCount": image.attempt_count,
                "imageSha256": hashlib.sha256(image.png_bytes).hexdigest(),
                "imageBytes": len(image.png_bytes),
                "elapsedSeconds": round(elapsed_seconds, 3),
            },
            indent=2,
        )
        + "\n",
        encoding="utf-8",
    )
    print(image_path.resolve())
    print(metadata_path.resolve())


if __name__ == "__main__":
    main()
