from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


ROOT = Path(__file__).parent
SOURCE = ROOT / "reference-native-25fps"
OUTPUT = ROOT / "pose-skeleton-debug.png"
BACKGROUND = np.array([60, 69, 80], dtype=np.int16)


def neighbors(mask: np.ndarray) -> list[np.ndarray]:
    padded = np.pad(mask, 1)
    return [
        padded[:-2, 1:-1], padded[:-2, 2:], padded[1:-1, 2:], padded[2:, 2:],
        padded[2:, 1:-1], padded[2:, :-2], padded[1:-1, :-2], padded[:-2, :-2],
    ]


def thin(binary: np.ndarray) -> np.ndarray:
    image = binary.copy().astype(bool)
    for _ in range(80):
        changed = False
        for phase in (0, 1):
            ns = neighbors(image)
            count = sum(n.astype(np.uint8) for n in ns)
            transitions = sum((~ns[i] & ns[(i + 1) % 8]).astype(np.uint8) for i in range(8))
            common = image & (count >= 2) & (count <= 6) & (transitions == 1)
            if phase == 0:
                remove = common & ~(ns[0] & ns[2] & ns[4]) & ~(ns[2] & ns[4] & ns[6])
            else:
                remove = common & ~(ns[0] & ns[2] & ns[6]) & ~(ns[0] & ns[4] & ns[6])
            if remove.any():
                image[remove] = False
                changed = True
        if not changed:
            break
    return image


def component_near_character(mask: np.ndarray, red: np.ndarray) -> np.ndarray:
    # Flood-fill all foreground components and retain the component overlapping the red costume.
    height, width = mask.shape
    seen = np.zeros_like(mask, dtype=bool)
    best = None
    best_score = -1
    for start_y, start_x in zip(*np.where(mask & ~seen)):
        stack = [(int(start_x), int(start_y))]
        seen[start_y, start_x] = True
        points: list[tuple[int, int]] = []
        red_count = 0
        while stack:
            x, y = stack.pop()
            points.append((x, y))
            red_count += int(red[y, x])
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    if dx == 0 and dy == 0:
                        continue
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < width and 0 <= ny < height and mask[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((nx, ny))
        score = red_count * 20 + len(points)
        if score > best_score:
            best_score = score
            best = points
    result = np.zeros_like(mask, dtype=bool)
    if best:
        xs, ys = zip(*best)
        result[np.array(ys), np.array(xs)] = True
    return result


frames = sorted(SOURCE.glob("frame_*.png"))
cell_width, cell_height, columns = 304, 170, 4
rows = (len(frames) + columns - 1) // columns
sheet = Image.new("RGB", (cell_width * columns, cell_height * rows), (25, 28, 33))

for index, path in enumerate(frames):
    source = Image.open(path).convert("RGB")
    array = np.asarray(source).astype(np.int16)
    distance = np.abs(array - BACKGROUND).sum(axis=2)
    red = (array[:, :, 0] > 70) & (array[:, :, 0] > array[:, :, 1] * 1.35) & (array[:, :, 0] > array[:, :, 2] * 1.15)
    bright_weapon = (array.max(axis=2) > 145) & ((array.max(axis=2) - array.min(axis=2)) < 75)
    foreground = (distance > 45) & ~bright_weapon
    character = component_near_character(foreground, red)
    skeleton = thin(character)

    ys, xs = np.where(character)
    if len(xs) == 0:
        continue
    left, right = max(0, xs.min() - 16), min(source.width, xs.max() + 17)
    top, bottom = max(0, ys.min() - 16), min(source.height, ys.max() + 17)
    crop = source.crop((left, top, right, bottom)).resize((cell_width - 16, cell_height - 28), Image.Resampling.NEAREST)
    overlay = Image.new("RGBA", crop.size, (0, 0, 0, 0))
    overlay_pixels = overlay.load()
    scale_x = crop.width / (right - left)
    scale_y = crop.height / (bottom - top)
    skel_y, skel_x = np.where(skeleton[top:bottom, left:right])
    for x, y in zip(skel_x, skel_y):
        px = min(crop.width - 1, int(x * scale_x))
        py = min(crop.height - 1, int(y * scale_y))
        for oy in range(-1, 2):
            for ox in range(-1, 2):
                if 0 <= px + ox < crop.width and 0 <= py + oy < crop.height:
                    overlay_pixels[px + ox, py + oy] = (0, 255, 255, 255)
    crop = Image.alpha_composite(crop.convert("RGBA"), overlay).convert("RGB")
    cell_x = (index % columns) * cell_width
    cell_y = (index // columns) * cell_height
    sheet.paste(crop, (cell_x + 8, cell_y + 22))
    ImageDraw.Draw(sheet).text((cell_x + 6, cell_y + 4), f"{index + 1:02d}", fill=(255, 255, 255))

sheet.save(OUTPUT)
print(OUTPUT)
