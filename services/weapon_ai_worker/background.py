from __future__ import annotations

from collections import deque

from PIL import Image


MINIMUM_TRANSPARENT_FRACTION = 0.50
MAXIMUM_UPRIGHT_ASPECT_RATIO = 0.58


def remove_connected_edge_background(image: Image.Image, tolerance: int = 96) -> Image.Image:
    """Remove only edge-connected pixels close to the estimated backdrop color."""
    source = image.convert("RGBA")
    width, height = source.size
    pixels = source.load()
    samples = [
        pixels[0, 0][:3],
        pixels[width - 1, 0][:3],
        pixels[0, height - 1][:3],
        pixels[width - 1, height - 1][:3],
    ]
    background = tuple(sum(sample[channel] for sample in samples) // len(samples) for channel in range(3))
    threshold = tolerance * tolerance
    visited = bytearray(width * height)
    queue: deque[tuple[int, int]] = deque()

    for x in range(width):
        queue.append((x, 0))
        queue.append((x, height - 1))
    for y in range(1, height - 1):
        queue.append((0, y))
        queue.append((width - 1, y))

    while queue:
        x, y = queue.popleft()
        index = y * width + x
        if visited[index]:
            continue
        visited[index] = 1
        red, green, blue, _ = pixels[x, y]
        distance = (red - background[0]) ** 2 + (green - background[1]) ** 2 + (blue - background[2]) ** 2
        if distance > threshold:
            continue
        pixels[x, y] = (red, green, blue, 0)
        if x > 0:
            queue.append((x - 1, y))
        if x + 1 < width:
            queue.append((x + 1, y))
        if y > 0:
            queue.append((x, y - 1))
        if y + 1 < height:
            queue.append((x, y + 1))

    return source


def has_sufficient_transparency(
    image: Image.Image,
    minimum_fraction: float = MINIMUM_TRANSPARENT_FRACTION,
) -> bool:
    alpha = image.getchannel("A")
    transparent_pixels = alpha.histogram()[0]
    return transparent_pixels / (image.width * image.height) >= minimum_fraction


def has_single_large_component(
    image: Image.Image,
    minimum_fraction: float = 0.02,
    alpha_threshold: int = 32,
) -> bool:
    """Reject collages while tolerating tiny detached sparks and antialiasing."""
    alpha = image.getchannel("A")
    pixels = alpha.load()
    width, height = image.size
    minimum_pixels = round(width * height * minimum_fraction)
    visited = bytearray(width * height)
    queue: deque[tuple[int, int]] = deque()
    large_components = 0

    for y in range(height):
        for x in range(width):
            index = y * width + x
            if visited[index] or pixels[x, y] < alpha_threshold:
                continue
            visited[index] = 1
            queue.append((x, y))
            size = 0
            while queue:
                current_x, current_y = queue.popleft()
                size += 1
                for next_x, next_y in (
                    (current_x - 1, current_y),
                    (current_x + 1, current_y),
                    (current_x, current_y - 1),
                    (current_x, current_y + 1),
                ):
                    if not (0 <= next_x < width and 0 <= next_y < height):
                        continue
                    next_index = next_y * width + next_x
                    if visited[next_index] or pixels[next_x, next_y] < alpha_threshold:
                        continue
                    visited[next_index] = 1
                    queue.append((next_x, next_y))
            if size >= minimum_pixels:
                large_components += 1
                if large_components > 1:
                    return False

    return large_components == 1


def has_upright_weapon_silhouette(
    image: Image.Image,
    maximum_aspect_ratio: float = MAXIMUM_UPRIGHT_ASPECT_RATIO,
    alpha_threshold: int = 32,
) -> bool:
    """Reject wide connected collages that component counting cannot distinguish."""
    if maximum_aspect_ratio <= 0:
        raise ValueError("maximum_aspect_ratio must be positive.")
    alpha = image.getchannel("A")
    visible = alpha.point(lambda value: 255 if value >= alpha_threshold else 0)
    bounds = visible.getbbox()
    if bounds is None:
        return False
    width = bounds[2] - bounds[0]
    height = bounds[3] - bounds[1]
    return height > 0 and width / height <= maximum_aspect_ratio
