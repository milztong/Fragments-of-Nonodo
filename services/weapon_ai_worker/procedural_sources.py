from __future__ import annotations

import hashlib
import itertools
import json
import random
import shutil
import uuid
from dataclasses import asdict, dataclass
from pathlib import Path

from PIL import Image, ImageDraw


GENERATOR_VERSION = "procedural-sword-source-v1"
CANVAS_WIDTH = 512
CANVAS_HEIGHT = 768
SUPERSAMPLE = 2
SUPPORTED_WEAPON_CLASSES = ("one-handed-sword", "greatsword")


@dataclass(frozen=True)
class WeaponPalette:
    name: str
    blade: str
    blade_light: str
    blade_shadow: str
    guard: str
    grip: str
    accent: str


@dataclass(frozen=True)
class WeaponDesign:
    weapon_class: str
    blade_style: str
    guard_style: str
    pommel_style: str
    palette: WeaponPalette


@dataclass(frozen=True)
class GeneratedWeaponSource:
    image: str
    caption_file: str
    caption: str
    sha256: str
    blade_style: str
    guard_style: str
    pommel_style: str
    palette: str


_PALETTES = (
    WeaponPalette("royal", "#DCE8F2", "#FFFFFF", "#75899E", "#D6A536", "#3A251C", "#4FA4FF"),
    WeaponPalette("ember", "#D6D8D8", "#FFF1D0", "#6C7075", "#9C3C22", "#3B1C18", "#FF7A24"),
    WeaponPalette("verdant", "#C9D8CF", "#F4FFF8", "#607A68", "#8A6B31", "#263B2D", "#53D88B"),
    WeaponPalette("frost", "#CFEFFF", "#FFFFFF", "#5B8EAC", "#8EBCC9", "#264453", "#79E8FF"),
    WeaponPalette("amethyst", "#DED9EC", "#FFFFFF", "#716587", "#7460A8", "#241D35", "#C573FF"),
    WeaponPalette("obsidian", "#59606B", "#BBC1CA", "#20252D", "#343942", "#19141B", "#E64C68"),
    WeaponPalette("sunsteel", "#E2DDD0", "#FFFFFF", "#8C8066", "#D29C2F", "#55301D", "#FFE066"),
    WeaponPalette("tide", "#CEDFE5", "#F6FFFF", "#527889", "#477F91", "#203840", "#43D6D1"),
)

_BLADE_STYLES = {
    "one-handed-sword": ("tapered", "leaf", "fullered", "flamberge", "split-tip", "falchion"),
    "greatsword": ("broad", "claymore", "fullered", "flamberge", "executioner", "rune-blade"),
}
_GUARD_STYLES = ("straight", "upswept", "downswept", "crescent", "winged")
_POMMEL_STYLES = ("disc", "diamond", "crown", "gem")


def generate_procedural_weapon_sources(
    output_directory: Path,
    *,
    weapon_class: str,
    count: int = 48,
    seed: int = 1701,
) -> tuple[GeneratedWeaponSource, ...]:
    if weapon_class not in SUPPORTED_WEAPON_CLASSES:
        raise ValueError("The procedural source generator supports sword classes only.")
    if not 1 <= count <= 256:
        raise ValueError("The source image count must be between 1 and 256.")

    output_root = output_directory.resolve()
    if output_root.exists():
        raise ValueError("The source output directory must not already exist.")
    staging_root = output_root.parent / f".{output_root.name}-{uuid.uuid4().hex}.pending"
    staging_root.mkdir(parents=True)

    try:
        designs = _select_designs(weapon_class, count, seed)
        generated: list[GeneratedWeaponSource] = []
        for index, design in enumerate(designs, start=1):
            image = render_weapon_source(design)
            slug = (
                f"{index:04d}_{design.blade_style}_{design.guard_style}_"
                f"{design.palette.name}"
            )
            image_name = slug + ".png"
            caption_name = slug + ".txt"
            caption = _caption(design)
            image.save(staging_root / image_name, format="PNG", optimize=True)
            (staging_root / caption_name).write_text(caption + "\n", encoding="utf-8")
            generated.append(
                GeneratedWeaponSource(
                    image=image_name,
                    caption_file=caption_name,
                    caption=caption,
                    sha256=hashlib.sha256(image.tobytes()).hexdigest(),
                    blade_style=design.blade_style,
                    guard_style=design.guard_style,
                    pommel_style=design.pommel_style,
                    palette=design.palette.name,
                )
            )

        manifest = {
            "formatVersion": 1,
            "generatorVersion": GENERATOR_VERSION,
            "weaponClass": weapon_class,
            "seed": seed,
            "count": len(generated),
            "items": [asdict(item) for item in generated],
        }
        (staging_root / "source-manifest.json").write_text(
            json.dumps(manifest, indent=2) + "\n",
            encoding="utf-8",
        )
        staging_root.rename(output_root)
    except Exception:
        shutil.rmtree(staging_root, ignore_errors=True)
        raise

    return tuple(generated)


def render_weapon_source(design: WeaponDesign) -> Image.Image:
    if design.weapon_class not in SUPPORTED_WEAPON_CLASSES:
        raise ValueError("Unsupported weapon class.")

    scale = SUPERSAMPLE
    image = Image.new(
        "RGBA",
        (CANVAS_WIDTH * scale, CANVAS_HEIGHT * scale),
        (0, 0, 0, 0),
    )
    draw = ImageDraw.Draw(image)
    geometry = _geometry(design.weapon_class)
    center = CANVAS_WIDTH // 2

    blade_points = _blade_points(
        center,
        geometry["tip"],
        geometry["blade_bottom"],
        design.blade_style,
        design.weapon_class,
    )
    _polygon(
        draw,
        blade_points,
        fill=design.palette.blade,
        outline="#151A21",
        width=5,
    )
    _blade_details(draw, design, geometry, center)
    _guard(draw, design.guard_style, design.palette, center, geometry["guard"])
    _grip(draw, design.palette, center, geometry["guard"], geometry["grip_bottom"])
    _pommel(draw, design.pommel_style, design.palette, center, geometry["pommel"])

    return image.resize(
        (CANVAS_WIDTH, CANVAS_HEIGHT),
        Image.Resampling.LANCZOS,
    )


def _select_designs(weapon_class: str, count: int, seed: int) -> list[WeaponDesign]:
    candidates = [
        WeaponDesign(weapon_class, blade, guard, pommel, palette)
        for blade, guard, pommel, palette in itertools.product(
            _BLADE_STYLES[weapon_class],
            _GUARD_STYLES,
            _POMMEL_STYLES,
            _PALETTES,
        )
    ]
    random.Random(seed).shuffle(candidates)
    return candidates[:count]


def _geometry(weapon_class: str) -> dict[str, int]:
    if weapon_class == "greatsword":
        return {"tip": 24, "blade_bottom": 548, "guard": 552, "grip_bottom": 706, "pommel": 724}
    return {"tip": 52, "blade_bottom": 520, "guard": 524, "grip_bottom": 672, "pommel": 692}


def _blade_points(
    center: int,
    tip: int,
    bottom: int,
    style: str,
    weapon_class: str,
) -> list[tuple[int, int]]:
    broad = 1.22 if weapon_class == "greatsword" else 1.0
    widths: dict[str, tuple[int, int, int]] = {
        "tapered": (16, 26, 34),
        "leaf": (14, 43, 27),
        "fullered": (18, 31, 34),
        "split-tip": (22, 34, 31),
        "falchion": (20, 43, 31),
        "broad": (23, 39, 43),
        "claymore": (17, 34, 39),
        "executioner": (30, 46, 49),
        "rune-blade": (20, 37, 42),
        "flamberge": (17, 35, 36),
    }
    top_width, middle_width, base_width = (
        round(value * broad) for value in widths[style]
    )
    quarter = tip + (bottom - tip) // 4
    middle = tip + (bottom - tip) // 2
    three_quarters = tip + (bottom - tip) * 3 // 4

    if style == "flamberge":
        return [
            (center, tip),
            (center + top_width, quarter - 22),
            (center + middle_width, quarter + 24),
            (center + top_width, middle - 20),
            (center + middle_width, middle + 28),
            (center + top_width + 4, three_quarters),
            (center + base_width, bottom),
            (center - base_width, bottom),
            (center - top_width - 4, three_quarters),
            (center - middle_width, middle + 28),
            (center - top_width, middle - 20),
            (center - middle_width, quarter + 24),
            (center - top_width, quarter - 22),
        ]
    if style == "falchion":
        return [
            (center + 6, tip),
            (center + middle_width + 12, quarter),
            (center + middle_width, middle),
            (center + base_width, bottom),
            (center - base_width + 8, bottom),
            (center - top_width, quarter),
        ]
    if style == "split-tip":
        return [
            (center, tip + 34),
            (center + top_width, tip),
            (center + middle_width, middle),
            (center + base_width, bottom),
            (center - base_width, bottom),
            (center - middle_width, middle),
            (center - top_width, tip),
        ]
    return [
        (center, tip),
        (center + top_width, quarter),
        (center + middle_width, middle),
        (center + base_width, bottom),
        (center - base_width, bottom),
        (center - middle_width, middle),
        (center - top_width, quarter),
    ]


def _blade_details(
    draw: ImageDraw.ImageDraw,
    design: WeaponDesign,
    geometry: dict[str, int],
    center: int,
) -> None:
    top = geometry["tip"] + 42
    bottom = geometry["blade_bottom"] - 12
    _line(draw, [(center - 7, top), (center - 10, bottom)], design.palette.blade_light, 5)
    _line(draw, [(center + 13, top + 25), (center + 17, bottom)], design.palette.blade_shadow, 7)
    if design.blade_style in {"fullered", "claymore", "rune-blade", "executioner"}:
        _line(draw, [(center, top + 16), (center, bottom - 8)], design.palette.accent, 5)
    if design.blade_style == "rune-blade":
        for y in range(top + 52, bottom - 20, 72):
            _line(draw, [(center - 8, y), (center + 8, y + 18), (center - 7, y + 34)], design.palette.accent, 5)


def _guard(
    draw: ImageDraw.ImageDraw,
    style: str,
    palette: WeaponPalette,
    center: int,
    y: int,
) -> None:
    if style == "straight":
        points = [(center - 112, y - 11), (center + 112, y - 11), (center + 112, y + 15), (center - 112, y + 15)]
    elif style == "upswept":
        points = [(center - 112, y + 22), (center - 28, y - 12), (center, y - 3), (center + 28, y - 12), (center + 112, y + 22), (center + 101, y + 39), (center + 24, y + 11), (center - 24, y + 11), (center - 101, y + 39)]
    elif style == "downswept":
        points = [(center - 111, y - 27), (center - 25, y - 6), (center + 25, y - 6), (center + 111, y - 27), (center + 105, y - 5), (center + 25, y + 17), (center - 25, y + 17), (center - 105, y - 5)]
    elif style == "crescent":
        points = [(center - 105, y - 30), (center - 53, y - 5), (center, y + 3), (center + 53, y - 5), (center + 105, y - 30), (center + 92, y + 10), (center + 42, y + 24), (center - 42, y + 24), (center - 92, y + 10)]
    else:
        points = [(center - 116, y - 8), (center - 62, y - 28), (center - 22, y - 5), (center, y - 15), (center + 22, y - 5), (center + 62, y - 28), (center + 116, y - 8), (center + 69, y + 24), (center + 24, y + 13), (center - 24, y + 13), (center - 69, y + 24)]
    _polygon(draw, points, palette.guard, "#17191E", 5)
    _ellipse(draw, (center - 16, y - 15, center + 16, y + 17), palette.accent, "#17191E", 4)


def _grip(
    draw: ImageDraw.ImageDraw,
    palette: WeaponPalette,
    center: int,
    guard_y: int,
    bottom: int,
) -> None:
    _rounded_rectangle(
        draw,
        (center - 22, guard_y + 5, center + 22, bottom),
        radius=13,
        fill=palette.grip,
        outline="#15171C",
        width=5,
    )
    for y in range(guard_y + 25, bottom - 4, 22):
        _line(draw, [(center - 18, y), (center + 18, y + 15)], palette.guard, 5)


def _pommel(
    draw: ImageDraw.ImageDraw,
    style: str,
    palette: WeaponPalette,
    center: int,
    y: int,
) -> None:
    if style == "disc":
        _ellipse(draw, (center - 30, y - 27, center + 30, y + 27), palette.guard, "#15171C", 5)
    elif style == "diamond":
        _polygon(draw, [(center, y - 36), (center + 31, y), (center, y + 31), (center - 31, y)], palette.guard, "#15171C", 5)
    elif style == "crown":
        _polygon(draw, [(center - 32, y - 28), (center - 14, y - 11), (center, y - 35), (center + 14, y - 11), (center + 32, y - 28), (center + 25, y + 24), (center - 25, y + 24)], palette.guard, "#15171C", 5)
    else:
        _ellipse(draw, (center - 29, y - 31, center + 29, y + 27), palette.guard, "#15171C", 5)
        _polygon(draw, [(center, y - 20), (center + 15, y), (center, y + 18), (center - 15, y)], palette.accent, "#15171C", 3)


def _caption(design: WeaponDesign) -> str:
    class_name = "one-handed sword" if design.weapon_class == "one-handed-sword" else "two-handed greatsword"
    return (
        f"original stylized {class_name}, {design.blade_style} blade, "
        f"{design.guard_style} guard, {design.pommel_style} pommel, "
        f"{design.palette.name} color theme, dark clean outline"
    )


def _scaled_points(points: list[tuple[int, int]]) -> list[tuple[int, int]]:
    return [(x * SUPERSAMPLE, y * SUPERSAMPLE) for x, y in points]


def _polygon(
    draw: ImageDraw.ImageDraw,
    points: list[tuple[int, int]],
    fill: str,
    outline: str,
    width: int,
) -> None:
    draw.polygon(
        _scaled_points(points),
        fill=fill,
        outline=outline,
        width=width * SUPERSAMPLE,
    )


def _line(
    draw: ImageDraw.ImageDraw,
    points: list[tuple[int, int]],
    fill: str,
    width: int,
) -> None:
    draw.line(
        _scaled_points(points),
        fill=fill,
        width=width * SUPERSAMPLE,
        joint="curve",
    )


def _ellipse(
    draw: ImageDraw.ImageDraw,
    bounds: tuple[int, int, int, int],
    fill: str,
    outline: str,
    width: int,
) -> None:
    draw.ellipse(
        tuple(value * SUPERSAMPLE for value in bounds),
        fill=fill,
        outline=outline,
        width=width * SUPERSAMPLE,
    )


def _rounded_rectangle(
    draw: ImageDraw.ImageDraw,
    bounds: tuple[int, int, int, int],
    *,
    radius: int,
    fill: str,
    outline: str,
    width: int,
) -> None:
    draw.rounded_rectangle(
        tuple(value * SUPERSAMPLE for value in bounds),
        radius=radius * SUPERSAMPLE,
        fill=fill,
        outline=outline,
        width=width * SUPERSAMPLE,
    )
