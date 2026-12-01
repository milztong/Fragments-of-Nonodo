from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageSequence


CANVAS_SIZE = (640, 360)
CLIP_LABELS = ("VORBEREITUNG", "ANGRIFF", "ABSCHLUSS")


def load_font(size: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    font_path = Path("C:/Windows/Fonts/arialbd.ttf")
    if font_path.exists():
        return ImageFont.truetype(str(font_path), size)
    return ImageFont.load_default()


def remove_matte(frame: Image.Image) -> Image.Image:
    rgba = frame.convert("RGBA")
    pixels = []
    for red, green, blue, alpha in rgba.getdata():
        is_yellow_matte = red >= 248 and green >= 248 and blue <= 12
        pixels.append((red, green, blue, 0 if is_yellow_matte else alpha))
    rgba.putdata(pixels)
    return rgba


def render_frame(sprite: Image.Image, title: str, clip_label: str) -> Image.Image:
    canvas = Image.new("RGBA", CANVAS_SIZE, (10, 15, 27, 255))
    draw = ImageDraw.Draw(canvas)

    for y in range(CANVAS_SIZE[1]):
        blend = y / CANVAS_SIZE[1]
        draw.line(
            (0, y, CANVAS_SIZE[0], y),
            fill=(10 + int(14 * blend), 15 + int(12 * blend), 27 + int(18 * blend), 255),
        )

    draw.ellipse((150, 285, 490, 325), fill=(0, 0, 0, 90))
    draw.line((85, 304, 555, 304), fill=(91, 110, 145, 180), width=2)

    enlarged = sprite.resize(
        (sprite.width * 2, sprite.height * 2),
        Image.Resampling.NEAREST,
    )
    x = (CANVAS_SIZE[0] - enlarged.width) // 2
    y = 48
    canvas.alpha_composite(enlarged, (x, y))

    title_font = load_font(24)
    label_font = load_font(17)
    draw.text((24, 18), title, font=title_font, fill=(255, 226, 123, 255))
    label_box = draw.textbbox((0, 0), clip_label, font=label_font)
    label_width = label_box[2] - label_box[0]
    draw.rounded_rectangle(
        (CANVAS_SIZE[0] - label_width - 42, 18, CANVAS_SIZE[0] - 20, 48),
        radius=8,
        fill=(155, 47, 36, 220),
    )
    draw.text(
        (CANVAS_SIZE[0] - label_width - 31, 23),
        clip_label,
        font=label_font,
        fill=(255, 255, 255, 255),
    )
    return canvas


def parse_frame_range(value: str, frame_count: int) -> range:
    start_text, end_text = value.split(":", maxsplit=1)
    start = int(start_text) if start_text else 0
    end = int(end_text) if end_text else frame_count
    if start < 0 or end > frame_count or start >= end:
        raise ValueError(f"Invalid frame range {value!r} for {frame_count} frames.")
    return range(start, end)


def build_preview(
    inputs: list[Path],
    output: Path,
    title: str,
    frame_ranges: list[str],
    speed: float,
) -> None:
    if len(inputs) != 3:
        raise ValueError("A card preview requires exactly three animation clips.")

    rendered_frames: list[Image.Image] = []
    durations: list[int] = []

    for clip_index, input_path in enumerate(inputs):
        with Image.open(input_path) as source:
            default_duration = int(source.info.get("duration", 80))
            source_frames = [frame.copy() for frame in ImageSequence.Iterator(source)]
            selected_indices = parse_frame_range(
                frame_ranges[clip_index],
                len(source_frames),
            )
            for frame_index in selected_indices:
                source_frame = source_frames[frame_index]
                sprite = remove_matte(source_frame)
                rendered_frames.append(
                    render_frame(sprite, title, CLIP_LABELS[clip_index])
                )
                duration = int(source_frame.info.get("duration", default_duration) * speed)
                durations.append(max(20, duration))

        durations[-1] += 140

    output.parent.mkdir(parents=True, exist_ok=True)
    rendered_frames[0].save(
        output,
        save_all=True,
        append_images=rendered_frames[1:],
        duration=durations,
        loop=0,
        disposal=2,
        optimize=False,
    )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--title", default="RAIN - FEUERKLINGE")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--ranges", nargs=3, default=(":", ":", ":"))
    parser.add_argument("--speed", type=float, default=1.0)
    parser.add_argument("inputs", type=Path, nargs=3)
    arguments = parser.parse_args()
    if arguments.speed <= 0:
        raise ValueError("Speed multiplier must be greater than zero.")
    build_preview(
        arguments.inputs,
        arguments.output,
        arguments.title,
        list(arguments.ranges),
        arguments.speed,
    )


if __name__ == "__main__":
    main()
