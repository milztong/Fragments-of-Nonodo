from __future__ import annotations

import argparse
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageSequence


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--columns", type=int, default=7)
    arguments = parser.parse_args()

    with Image.open(arguments.input) as source:
        frames = [frame.convert("RGB") for frame in ImageSequence.Iterator(source)]

    width, height = frames[0].size
    cell_width = width + 12
    cell_height = height + 28
    rows = math.ceil(len(frames) / arguments.columns)
    sheet = Image.new(
        "RGB",
        (arguments.columns * cell_width, rows * cell_height),
        (28, 31, 40),
    )
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default()

    for index, frame in enumerate(frames):
        column = index % arguments.columns
        row = index // arguments.columns
        x = column * cell_width + 6
        y = row * cell_height + 22
        sheet.paste(frame, (x, y))
        draw.text((x, y - 16), str(index), font=font, fill=(255, 255, 255))

    arguments.output.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(arguments.output)


if __name__ == "__main__":
    main()
