from __future__ import annotations

import argparse
import hashlib
import json
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any


def build_candidate_payload(source: dict[str, Any], seed: int) -> dict[str, Any]:
    payload = dict(source)
    payload["requestId"] = f"{source['requestId']}-seed-{seed}"
    payload["variationSeed"] = seed
    return payload


def main() -> None:
    parser = argparse.ArgumentParser(description="Request reproducible candidates from a running worker")
    parser.add_argument("request", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("seeds", type=int, nargs="+")
    parser.add_argument("--server-url", default="http://127.0.0.1:8765")
    arguments = parser.parse_args()

    source: dict[str, Any] = json.loads(arguments.request.read_text(encoding="utf-8"))
    arguments.output.mkdir(parents=True, exist_ok=True)

    for seed in arguments.seeds:
        payload = build_candidate_payload(source, seed)
        request_id = payload["requestId"]
        request = urllib.request.Request(
            f"{arguments.server_url.rstrip('/')}/v1/weapons/generate",
            data=json.dumps(payload).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        try:
            with urllib.request.urlopen(request, timeout=600) as response:
                png_bytes = response.read()
                metadata = {
                    "formatVersion": 1,
                    "requestId": request_id,
                    "variationSeed": seed,
                    "providerRequestId": response.headers.get("X-Weapon-Request-Id"),
                    "provider": response.headers.get("X-Weapon-Provider"),
                    "model": response.headers.get("X-Weapon-Model"),
                    "selectedSeed": int(response.headers["X-Weapon-Seed"]),
                    "attemptCount": int(response.headers["X-Weapon-Attempts"]),
                    "imageSha256": hashlib.sha256(png_bytes).hexdigest(),
                    "imageBytes": len(png_bytes),
                }
        except urllib.error.HTTPError as exception:
            try:
                error_code = json.loads(exception.read()).get("error", "unknown_error")
            except (json.JSONDecodeError, UnicodeDecodeError, AttributeError):
                error_code = "unknown_error"
            print(
                f"REJECTED seed={seed} status={exception.code} reason={error_code}",
                flush=True,
            )
            continue

        image_path = arguments.output / f"{request_id}.png"
        metadata_path = arguments.output / f"{request_id}.metadata.json"
        image_path.write_bytes(png_bytes)
        metadata_path.write_text(json.dumps(metadata, indent=2) + "\n", encoding="utf-8")
        print(f"ACCEPTED seed={seed} image={image_path.resolve()}", flush=True)


if __name__ == "__main__":
    main()
