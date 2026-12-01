from __future__ import annotations

import importlib.util
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).parent
PARENT_RENDERER = ROOT.parent / "render_stickfigure_sequence.py"
POSE_PATH = ROOT / "video-pose-25fps.json"
BODY_DIR = ROOT / "stickfigure-body-25fps"
WEAPON_DIR = ROOT / "stickfigure-weapon-25fps"
COMPOSITE_DIR = ROOT / "stickfigure-composite-25fps"
EFFECT_DIR = ROOT / "stickfigure-effects-25fps"
CONTACT_SHEET = ROOT / "stickfigure-class-attack-contact-sheet.png"
PREVIEW_GIF = ROOT / "stickfigure-class-attack-preview-25fps.gif"
ACTION_BOUNDS = (340, 150, 1580, 950)


def draw_slash_effect(source_path: Path, transform: dict[str, object], canvas_size: tuple[int, int]) -> Image.Image:
    source = np.asarray(Image.open(source_path).convert("RGB"), dtype=np.int16)
    red, green, blue = source[:, :, 0], source[:, :, 1], source[:, :, 2]
    spread = np.maximum.reduce([red, green, blue]) - np.minimum.reduce([red, green, blue])
    mask = (red > 170) & (green > 170) & (blue > 170) & (spread < 35)
    x0, y0, x1, y1 = ACTION_BOUNDS
    allowed = np.zeros(mask.shape, dtype=bool)
    allowed[y0:y1, x0:x1] = True
    mask &= allowed

    alpha = Image.fromarray((mask.astype(np.uint8) * 255), mode="L")
    scale = float(transform["scale"])
    source_center = np.asarray(transform["source_center"], dtype=np.float32)
    target_center = np.asarray(transform["target_center"], dtype=np.float32)
    scaled_size = (max(1, round(alpha.width * scale)), max(1, round(alpha.height * scale)))
    # The reference is pixel art, but our fighter uses clean vector-like lines.
    # Lanczos scaling plus a small blur turns the stepped source silhouette into
    # a smooth slash ribbon without changing its frame timing or trajectory.
    scaled = alpha.resize(scaled_size, Image.Resampling.LANCZOS)
    offset_x = round(target_center[0] - source_center[0] * scale)
    offset_y = round(target_center[1] - source_center[1] * scale)
    placed = Image.new("L", canvas_size, 0)
    placed.paste(scaled, (offset_x, offset_y))

    glow_mask = placed.filter(ImageFilter.GaussianBlur(radius=5))
    core_mask = placed.filter(ImageFilter.GaussianBlur(radius=1.2))
    glow = Image.new("RGBA", canvas_size, (72, 165, 255, 0))
    glow.putalpha(glow_mask.point(lambda value: round(value * 0.42)))
    core = Image.new("RGBA", canvas_size, (225, 245, 255, 0))
    core.putalpha(core_mask.point(lambda value: round(value * 0.72)))
    return Image.alpha_composite(glow, core)


def load_shared_renderer():
    spec = importlib.util.spec_from_file_location("swordsman_stickfigure_renderer", PARENT_RENDERER)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Could not load {PARENT_RENDERER}")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main() -> None:
    shared = load_shared_renderer()
    pose_data = json.loads(POSE_PATH.read_text(encoding="utf-8"))
    for directory in (BODY_DIR, WEAPON_DIR, EFFECT_DIR, COMPOSITE_DIR):
        directory.mkdir(parents=True, exist_ok=True)

    previews: list[Image.Image] = []
    animation_frames: list[Image.Image] = []
    sample_every = 5
    for frame in pose_data["frames"]:
        index = int(frame["frame"]) + 1
        body = shared.draw_body(frame["keypoints"])
        weapon = shared.draw_weapon(frame["keypoints"])
        effect = draw_slash_effect(ROOT / "reference-native-25fps" / frame["source"], pose_data["transform"], shared.CANVAS_SIZE)
        composite = Image.alpha_composite(effect, weapon)
        composite = Image.alpha_composite(composite, body)
        body.save(BODY_DIR / f"frame_{index:03d}.png")
        weapon.save(WEAPON_DIR / f"frame_{index:03d}.png")
        effect.save(EFFECT_DIR / f"frame_{index:03d}.png")
        composite.save(COMPOSITE_DIR / f"frame_{index:03d}.png")

        background = Image.new("RGBA", shared.CANVAS_SIZE, (60, 69, 80, 255))
        background.alpha_composite(composite)
        animation_frames.append(background.convert("RGB").resize((608, 225), Image.Resampling.NEAREST))
        if (index - 1) % sample_every == 0:
            bounds = composite.getbbox() or (0, 0, shared.CANVAS_SIZE[0], shared.CANVAS_SIZE[1])
            left, top, right, bottom = bounds
            crop = background.crop((
                max(0, left - 24), max(0, top - 24),
                min(shared.CANVAS_SIZE[0], right + 24), min(shared.CANVAS_SIZE[1], bottom + 24),
            ))
            crop.thumbnail((292, 210), Image.Resampling.NEAREST)
            cell = Image.new("RGB", (304, 236), (24, 27, 32))
            cell.paste(crop.convert("RGB"), ((304 - crop.width) // 2, 22 + (210 - crop.height) // 2))
            ImageDraw.Draw(cell).text((6, 4), f"{index:03d}", fill=(255, 255, 255))
            previews.append(cell)

    columns = 5
    rows = (len(previews) + columns - 1) // columns
    sheet = Image.new("RGB", (columns * 304, rows * 236), (24, 27, 32))
    for index, preview in enumerate(previews):
        sheet.paste(preview, ((index % columns) * 304, (index // columns) * 236))
    sheet.save(CONTACT_SHEET)
    animation_frames[0].save(
        PREVIEW_GIF,
        save_all=True,
        append_images=animation_frames[1:],
        duration=40,
        loop=0,
        optimize=False,
    )
    print(f"Rendered {len(animation_frames)} class-attack frames at 25 FPS")
    print(CONTACT_SHEET)
    print(PREVIEW_GIF)


if __name__ == "__main__":
    main()
