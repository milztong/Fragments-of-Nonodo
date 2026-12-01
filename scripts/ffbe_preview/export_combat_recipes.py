"""Pack the FFBE clips referenced by card recipes into mobile-friendly atlases.

The source archive remains an authoring input. Unity builds only receive the small
set of atlases referenced by prototype-content.json; Python and the multi-gigabyte
archive are never required at runtime.
"""

from __future__ import annotations

import argparse
import io
import json
import math
import shutil
import zipfile
from pathlib import Path

from PIL import Image, ImageSequence


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=Path)
    parser.add_argument("catalog", type=Path)
    parser.add_argument("content", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--characters", type=Path)
    parser.add_argument("--pixels-per-unit", type=int, default=32)
    parser.add_argument("--max-texture-size", type=int, default=4096)
    parser.add_argument("--include-unapproved", action="store_true")
    return parser.parse_args()


def referenced_clips(
    content: dict, include_unapproved: bool, characters: dict | None = None
) -> set[tuple[str, str]]:
    result: set[tuple[str, str]] = set()
    for card in content.get("cards", []):
        recipe = card.get("animationRecipe")
        if not recipe:
            continue
        if not include_unapproved and recipe.get("status") != "PreviewApproved":
            continue
        for clip in recipe.get("clips", []):
            result.add((clip["sourceUnitId"], clip["animationKey"]))
    if characters:
        for character in characters.get("characters", []):
            for animation_key in character.get("animationKeys", []):
                result.add((character["sourceUnitId"], animation_key))
    return result


def source_entries(catalog: dict) -> dict[tuple[str, str], str]:
    return {
        (unit["id"], animation["key"]): animation["entry"]
        for unit in catalog.get("units", [])
        for animation in unit.get("animations", [])
    }


def decode_frames(data: bytes) -> tuple[list[Image.Image], list[int]]:
    frames: list[Image.Image] = []
    durations: list[int] = []
    with Image.open(io.BytesIO(data)) as animation:
        fallback_duration = animation.info.get("duration", 100)
        for source in ImageSequence.Iterator(animation):
            frames.append(source.convert("RGBA"))
            durations.append(max(20, int(source.info.get("duration", fallback_duration))))
    return frames, durations


def pack_animation(
    frames: list[Image.Image],
    durations: list[int],
    output: Path,
    unit_id: str,
    animation_key: str,
    pixels_per_unit: int,
    max_texture_size: int,
) -> None:
    width = max(frame.width for frame in frames)
    height = max(frame.height for frame in frames)
    columns = max_texture_size // width
    rows = max_texture_size // height
    if columns < 1 or rows < 1:
        raise ValueError(
            f"Frame {unit_id}/{animation_key} ({width}x{height}) exceeds "
            f"the {max_texture_size}px atlas limit"
        )

    frames_per_page = columns * rows
    page_count = math.ceil(len(frames) / frames_per_page)
    page_names: list[str] = []
    manifest_frames = []
    output.mkdir(parents=True, exist_ok=True)
    for existing in output.glob("atlas*.png"):
        existing.unlink()

    for page_index in range(page_count):
        page_start = page_index * frames_per_page
        page_end = min(len(frames), page_start + frames_per_page)
        page_frame_count = page_end - page_start
        used_rows = math.ceil(page_frame_count / columns)
        atlas_width = min(columns, page_frame_count) * width
        atlas_height = used_rows * height
        atlas = Image.new("RGBA", (atlas_width, atlas_height), (0, 0, 0, 0))
        page_name = f"atlas_{page_index:03d}.png"
        page_names.append(page_name)
        for index in range(page_start, page_end):
            frame = frames[index]
            duration = durations[index]
            page_slot = index - page_start
            column = page_slot % columns
            row_from_top = page_slot // columns
            left = column * width
            top = row_from_top * height
            atlas.alpha_composite(frame, (left, top))
            manifest_frames.append(
                {
                    "page": page_index,
                    "x": left,
                    "y": atlas_height - top - height,
                    "width": width,
                    "height": height,
                    "durationMs": duration,
                }
            )
        atlas.save(output / page_name, optimize=True)

    manifest = {
        "sourceUnitId": unit_id,
        "animationKey": animation_key,
        "pixelsPerUnit": pixels_per_unit,
        "pages": page_names,
        "frames": manifest_frames,
    }
    (output / "manifest.json").write_text(
        json.dumps(manifest, separators=(",", ":")), encoding="utf-8"
    )


def main() -> None:
    args = parse_args()
    content = json.loads(args.content.read_text(encoding="utf-8"))
    catalog = json.loads(args.catalog.read_text(encoding="utf-8"))
    characters = (
        json.loads(args.characters.read_text(encoding="utf-8"))
        if args.characters
        else None
    )
    requested = sorted(
        referenced_clips(content, args.include_unapproved, characters)
    )
    entries = source_entries(catalog)
    missing = [key for key in requested if key not in entries]
    if missing:
        raise ValueError(f"Missing catalog entries: {missing}")

    marker = args.output / ".generated-by-export_combat_recipes"
    if args.output.exists():
        if any(args.output.iterdir()) and not marker.exists():
            raise ValueError(
                f"Refusing to replace unmarked output directory: {args.output}"
            )
        shutil.rmtree(args.output)
    args.output.mkdir(parents=True, exist_ok=True)
    marker.write_text("generated; do not edit\n", encoding="utf-8")

    with zipfile.ZipFile(args.archive) as archive:
        for unit_id, animation_key in requested:
            target = args.output / unit_id / animation_key
            frames, durations = decode_frames(archive.read(entries[(unit_id, animation_key)]))
            pack_animation(
                frames,
                durations,
                target,
                unit_id,
                animation_key,
                args.pixels_per_unit,
                args.max_texture_size,
            )
            print(f"{unit_id}/{animation_key}: {len(frames)} frames")


if __name__ == "__main__":
    main()
