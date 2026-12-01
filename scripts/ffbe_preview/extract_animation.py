"""Decode one archived GIF into a runtime-loadable PNG sequence."""

from __future__ import annotations

import argparse
import io
import json
import zipfile
from pathlib import Path

from PIL import Image, ImageSequence


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=Path)
    parser.add_argument("entry")
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    manifest_path = args.output / "manifest.json"
    if manifest_path.exists():
        print(manifest_path)
        return

    args.output.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(args.archive) as archive:
        data = archive.read(args.entry)

    frames = []
    with Image.open(io.BytesIO(data)) as animation:
        for index, frame in enumerate(ImageSequence.Iterator(animation)):
            filename = f"frame_{index:04d}.png"
            frame.convert("RGBA").save(args.output / filename, optimize=True)
            frames.append(
                {
                    "file": filename,
                    "durationMs": max(20, int(frame.info.get("duration", animation.info.get("duration", 100)))),
                }
            )

    temporary = manifest_path.with_suffix(".tmp")
    temporary.write_text(json.dumps({"frames": frames}, separators=(",", ":")), encoding="utf-8")
    temporary.replace(manifest_path)
    print(manifest_path)


if __name__ == "__main__":
    main()
