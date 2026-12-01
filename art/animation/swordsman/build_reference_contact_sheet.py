from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).parent
SOURCE = ROOT / "reference-native-25fps"
OUTPUT = ROOT / "reference-native-31-contact-sheet.png"
BACKGROUND = (60, 69, 80)


def foreground_bounds(image: Image.Image) -> tuple[int, int, int, int]:
    pixels = image.convert("RGB")
    mask = Image.new("1", pixels.size)
    source = pixels.load()
    target = mask.load()
    for y in range(pixels.height):
        for x in range(pixels.width):
            r, g, b = source[x, y]
            distance = abs(r - BACKGROUND[0]) + abs(g - BACKGROUND[1]) + abs(b - BACKGROUND[2])
            target[x, y] = 255 if distance > 30 else 0
    bounds = mask.getbbox()
    if bounds is None:
        return (0, 0, pixels.width, pixels.height)
    left, top, right, bottom = bounds
    return (max(0, left - 24), max(0, top - 24), min(pixels.width, right + 24), min(pixels.height, bottom + 24))


frames = sorted(SOURCE.glob("frame_*.png"))
cell_width = 360
cell_height = 260
columns = 4
rows = (len(frames) + columns - 1) // columns
sheet = Image.new("RGB", (columns * cell_width, rows * cell_height), (28, 32, 38))
draw = ImageDraw.Draw(sheet)

for index, path in enumerate(frames):
    image = Image.open(path).convert("RGB")
    bounds = foreground_bounds(image)
    crop = image.crop(bounds)
    crop.thumbnail((cell_width - 20, cell_height - 42), Image.Resampling.NEAREST)
    x = (index % columns) * cell_width + (cell_width - crop.width) // 2
    y = (index // columns) * cell_height + 30 + (cell_height - 36 - crop.height) // 2
    sheet.paste(crop, (x, y))
    draw.text((index % columns * cell_width + 8, index // columns * cell_height + 8), f"{index + 1:02d}", fill=(255, 255, 255))

sheet.save(OUTPUT)
print(OUTPUT)
