from __future__ import annotations

import math
import re
from dataclasses import dataclass
from typing import Any


class RequestValidationError(ValueError):
    """Raised when an external generation request violates the shared contract."""


@dataclass(frozen=True)
class Area:
    x: float
    y: float
    width: float
    height: float

    @property
    def right(self) -> float:
        return self.x + self.width

    @property
    def top(self) -> float:
        return self.y + self.height

    def contains(self, other: Area) -> bool:
        return (
            other.x >= self.x
            and other.y >= self.y
            and other.right <= self.right
            and other.top <= self.top
        )


@dataclass(frozen=True)
class Canvas:
    width: int
    height: int
    orientation: str


@dataclass(frozen=True)
class GenerationRequest:
    format_version: int
    request_id: str
    weapon_class_id: str
    rig_profile: str
    shape_description: str
    theme: str
    material: str
    rarity: str
    color_palette: tuple[str, ...]
    canvas: Canvas
    allowed_bounds: Area
    grip_area: Area
    outline_style: str
    light_direction: str
    variation_seed: int | None


_REQUIRED_ROOT_FIELDS = {
    "formatVersion",
    "requestId",
    "weaponClassId",
    "rigProfile",
    "shapeDescription",
    "theme",
    "material",
    "rarity",
    "colorPalette",
    "canvas",
    "allowedBounds",
    "gripArea",
    "outlineStyle",
    "lightDirection",
}
_ROOT_FIELDS = _REQUIRED_ROOT_FIELDS | {"variationSeed"}
_RIG_PROFILES = {"Blade", "HeavyBlade", "FocusStaff"}
_RARITIES = {"Common", "Rare", "Epic", "Legendary"}
_OUTLINES = {"Clean", "Ink", "Energy"}
_LIGHT_DIRECTIONS = {"UpperLeft", "UpperRight", "Front"}
_COLOR_PATTERN = re.compile(r"^#[0-9A-F]{6}$")
_WEAPON_CLASS_ID_PATTERN = re.compile(r"^[a-z][a-z0-9]*(?:[.-][a-z0-9]+)*$")


def parse_generation_request(payload: Any) -> GenerationRequest:
    root = _require_object(payload, "request")
    unknown = set(root) - _ROOT_FIELDS
    missing = _REQUIRED_ROOT_FIELDS - set(root)
    if unknown or missing:
        raise RequestValidationError("Request fields do not match format version 2.")

    format_version = _require_integer(root["formatVersion"], "formatVersion")
    if format_version != 2:
        raise RequestValidationError("Unsupported formatVersion.")

    request_id = _require_text(root["requestId"], "requestId")
    theme = _require_text(root["theme"], "theme")
    material = _require_text(root["material"], "material")
    weapon_class_id = _require_weapon_class_id(root["weaponClassId"])
    rig_profile = _require_member(root["rigProfile"], _RIG_PROFILES, "rigProfile")
    shape_description = _require_text(
        root["shapeDescription"], "shapeDescription", maximum_length=240
    )
    rarity = _require_member(root["rarity"], _RARITIES, "rarity")
    outline = _require_member(root["outlineStyle"], _OUTLINES, "outlineStyle")
    light = _require_member(root["lightDirection"], _LIGHT_DIRECTIONS, "lightDirection")
    palette = _parse_palette(root["colorPalette"])
    canvas = _parse_canvas(root["canvas"])
    allowed = _parse_area(root["allowedBounds"], "allowedBounds")
    grip = _parse_area(root["gripArea"], "gripArea")

    if (
        allowed.x < 0.02
        or allowed.y < 0.02
        or allowed.right > 0.98
        or allowed.top > 0.98
    ):
        raise RequestValidationError("allowedBounds must leave a transparent margin.")
    if not allowed.contains(grip) or grip.top > 0.35:
        raise RequestValidationError("gripArea must be inside the lower weapon bounds.")

    variation_seed = root.get("variationSeed")
    if variation_seed is not None:
        variation_seed = _require_integer(variation_seed, "variationSeed")
        if not 0 <= variation_seed <= 2_147_483_647:
            raise RequestValidationError("variationSeed must fit a non-negative 32-bit integer.")

    return GenerationRequest(
        format_version=format_version,
        request_id=request_id,
        weapon_class_id=weapon_class_id,
        rig_profile=rig_profile,
        shape_description=shape_description,
        theme=theme,
        material=material,
        rarity=rarity,
        color_palette=palette,
        canvas=canvas,
        allowed_bounds=allowed,
        grip_area=grip,
        outline_style=outline,
        light_direction=light,
        variation_seed=variation_seed,
    )


def _parse_canvas(value: Any) -> Canvas:
    canvas = _require_object(value, "canvas")
    if set(canvas) != {"width", "height", "orientation"}:
        raise RequestValidationError("canvas fields are invalid.")
    width = _require_integer(canvas["width"], "canvas.width")
    height = _require_integer(canvas["height"], "canvas.height")
    if not 256 <= width <= 2048 or not 256 <= height <= 2048:
        raise RequestValidationError("canvas dimensions are outside the supported range.")
    if width * height > 4_194_304:
        raise RequestValidationError("canvas pixel count exceeds the supported range.")
    if canvas["orientation"] != "Portrait" or height <= width:
        raise RequestValidationError("canvas must be portrait-oriented.")
    return Canvas(width=width, height=height, orientation="Portrait")


def _parse_area(value: Any, name: str) -> Area:
    source = _require_object(value, name)
    if set(source) != {"x", "y", "width", "height"}:
        raise RequestValidationError(f"{name} fields are invalid.")
    numbers = tuple(_require_number(source[key], f"{name}.{key}") for key in ("x", "y", "width", "height"))
    area = Area(*numbers)
    if (
        area.x < 0
        or area.y < 0
        or area.width <= 0
        or area.height <= 0
        or area.right > 1
        or area.top > 1
    ):
        raise RequestValidationError(f"{name} must fit inside the normalized canvas.")
    return area


def _parse_palette(value: Any) -> tuple[str, ...]:
    if not isinstance(value, list) or not 2 <= len(value) <= 6:
        raise RequestValidationError("colorPalette must contain two to six colors.")
    colors: list[str] = []
    for item in value:
        if not isinstance(item, str):
            raise RequestValidationError("colorPalette entries must be strings.")
        normalized = item.upper()
        if not normalized.startswith("#"):
            normalized = "#" + normalized
        if not _COLOR_PATTERN.fullmatch(normalized):
            raise RequestValidationError("colorPalette entries must be #RRGGBB values.")
        colors.append(normalized)
    if len(set(colors)) != len(colors):
        raise RequestValidationError("colorPalette cannot contain duplicate colors.")
    return tuple(colors)


def _require_object(value: Any, name: str) -> dict[str, Any]:
    if not isinstance(value, dict) or not all(isinstance(key, str) for key in value):
        raise RequestValidationError(f"{name} must be an object.")
    return value


def _require_integer(value: Any, name: str) -> int:
    if isinstance(value, bool) or not isinstance(value, int):
        raise RequestValidationError(f"{name} must be an integer.")
    return value


def _require_number(value: Any, name: str) -> float:
    if isinstance(value, bool) or not isinstance(value, (int, float)):
        raise RequestValidationError(f"{name} must be a number.")
    result = float(value)
    if not math.isfinite(result):
        raise RequestValidationError(f"{name} must be finite.")
    return result


def _require_text(value: Any, name: str, maximum_length: int = 80) -> str:
    if not isinstance(value, str):
        raise RequestValidationError(f"{name} must be text.")
    result = value.strip()
    if not result or len(value) > maximum_length or any(ord(character) < 32 or ord(character) == 127 for character in value):
        raise RequestValidationError(
            f"{name} must contain one to {maximum_length} visible characters."
        )
    return result


def _require_weapon_class_id(value: Any) -> str:
    if (
        not isinstance(value, str)
        or len(value) > 64
        or not _WEAPON_CLASS_ID_PATTERN.fullmatch(value)
    ):
        raise RequestValidationError("weaponClassId is invalid.")
    return value


def _require_member(value: Any, allowed: set[str], name: str) -> str:
    if not isinstance(value, str) or value not in allowed:
        raise RequestValidationError(f"{name} is not supported.")
    return value
