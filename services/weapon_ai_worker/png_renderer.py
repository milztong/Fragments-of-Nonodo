from __future__ import annotations

import struct
import zlib

from .contracts import GenerationRequest

Color = tuple[int, int, int, int]


def render_placeholder_png(request: GenerationRequest) -> bytes:
    """Render a deterministic transparent test weapon without external libraries."""
    width = request.canvas.width
    height = request.canvas.height
    pixels = bytearray(width * height * 4)
    primary = _parse_color(request.color_palette[0])
    accent = _parse_color(request.color_palette[1])
    dark = (22, 25, 31, 255)

    bounds = request.allowed_bounds
    grip = request.grip_area
    left = round(bounds.x * width)
    right = round(bounds.right * width) - 1
    bottom = round(grip.y * height)
    grip_top = round(grip.top * height)
    top = round(bounds.top * height) - 1
    center = round((grip.x + grip.width / 2) * width)
    span = max(4, right - left + 1)

    if request.rig_profile == "FocusStaff":
        shaft_half = max(3, span // 26)
        _rect(pixels, width, height, center - shaft_half - 2, bottom, center + shaft_half + 2, top - span // 8, dark)
        _rect(pixels, width, height, center - shaft_half, bottom + 2, center + shaft_half, top - span // 8, primary)
        orb_radius = max(10, min(span // 7, (top - bottom) // 10))
        _circle(pixels, width, height, center, top - orb_radius, orb_radius + 3, dark)
        _circle(pixels, width, height, center, top - orb_radius, orb_radius, accent)
    else:
        blade_half = max(6, span // (8 if request.rig_profile == "HeavyBlade" else 13))
        guard_half = max(blade_half * 2, span // 4)
        pommel_radius = max(5, blade_half // 2)
        blade_bottom = min(top - 8, grip_top + max(8, height // 60))

        _rect(pixels, width, height, center - max(4, blade_half // 3) - 2, bottom, center + max(4, blade_half // 3) + 2, grip_top, dark)
        _rect(pixels, width, height, center - max(3, blade_half // 3), bottom + 2, center + max(3, blade_half // 3), grip_top, accent)
        _circle(pixels, width, height, center, bottom + pommel_radius, pommel_radius + 2, dark)
        _circle(pixels, width, height, center, bottom + pommel_radius, pommel_radius, accent)
        guard_y = blade_bottom - max(4, height // 120)
        _rect(pixels, width, height, center - guard_half, guard_y - 4, center + guard_half, guard_y + 4, dark)
        _rect(pixels, width, height, center - guard_half + 3, guard_y - 2, center + guard_half - 3, guard_y + 2, accent)
        _blade(pixels, width, height, center, blade_bottom, top, blade_half + 3, dark)
        _blade(pixels, width, height, center, blade_bottom + 3, top - 5, blade_half, primary)
        highlight = (min(primary[0] + 55, 255), min(primary[1] + 55, 255), min(primary[2] + 55, 255), 255)
        _rect(pixels, width, height, center - blade_half // 2, blade_bottom + 10, center - blade_half // 2 + 2, top - 10, highlight)

    return _encode_rgba_png(width, height, pixels)


def _blade(pixels: bytearray, width: int, height: int, center: int, bottom: int, top: int, half_width: int, color: Color) -> None:
    tip_height = max(10, min((top - bottom) // 5, half_width * 3))
    _rect(pixels, width, height, center - half_width, bottom, center + half_width, top - tip_height, color)
    for y in range(top - tip_height, top + 1):
        progress = (top - y) / max(1, tip_height)
        current_half = max(0, round(half_width * progress))
        _rect(pixels, width, height, center - current_half, y, center + current_half, y, color)


def _rect(pixels: bytearray, width: int, height: int, x0: int, y0: int, x1: int, y1: int, color: Color) -> None:
    x0, x1 = sorted((max(0, x0), min(width - 1, x1)))
    y0, y1 = sorted((max(0, y0), min(height - 1, y1)))
    for y in range(y0, y1 + 1):
        row = height - 1 - y
        for x in range(x0, x1 + 1):
            offset = (row * width + x) * 4
            pixels[offset : offset + 4] = bytes(color)


def _circle(pixels: bytearray, width: int, height: int, center_x: int, center_y: int, radius: int, color: Color) -> None:
    squared = radius * radius
    for y in range(center_y - radius, center_y + radius + 1):
        for x in range(center_x - radius, center_x + radius + 1):
            if (x - center_x) ** 2 + (y - center_y) ** 2 <= squared:
                _rect(pixels, width, height, x, y, x, y, color)


def _parse_color(value: str) -> Color:
    return (int(value[1:3], 16), int(value[3:5], 16), int(value[5:7], 16), 255)


def _encode_rgba_png(width: int, height: int, pixels: bytearray) -> bytes:
    scanlines = bytearray()
    stride = width * 4
    for row in range(height):
        scanlines.append(0)
        scanlines.extend(pixels[row * stride : (row + 1) * stride])
    signature = b"\x89PNG\r\n\x1a\n"
    header = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    return signature + _chunk(b"IHDR", header) + _chunk(b"IDAT", zlib.compress(scanlines, 9)) + _chunk(b"IEND", b"")


def _chunk(kind: bytes, data: bytes) -> bytes:
    body = kind + data
    return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)
