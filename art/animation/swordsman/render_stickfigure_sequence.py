from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).parent
POSE_PATH = ROOT / "video-pose-25fps.json"
BODY_DIR = ROOT / "stickfigure-body-25fps"
WEAPON_DIR = ROOT / "stickfigure-weapon-25fps"
COMPOSITE_DIR = ROOT / "stickfigure-composite-25fps"
CONTACT_SHEET = ROOT / "stickfigure-31-contact-sheet.png"
PREVIEW_GIF = ROOT / "stickfigure-light-attack-preview-25fps.gif"
CANVAS_SIZE = (1216, 450)

BLACK = (10, 10, 12, 255)
EDGE = (43, 47, 55, 255)
STEEL_DARK = (70, 76, 86, 255)
STEEL = (205, 216, 226, 255)
STEEL_LIGHT = (250, 252, 255, 255)
GRIP = (69, 47, 31, 255)


def midpoint(a: tuple[float, float], b: tuple[float, float]) -> tuple[float, float]:
    return ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)


def distance(a: tuple[float, float], b: tuple[float, float]) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def normalized(a: tuple[float, float], b: tuple[float, float]) -> tuple[float, float]:
    dx, dy = b[0] - a[0], b[1] - a[1]
    length = max(0.001, math.hypot(dx, dy))
    return (dx / length, dy / length)


def perpendicular(vector: tuple[float, float]) -> tuple[float, float]:
    return (-vector[1], vector[0])


def add(a: tuple[float, float], b: tuple[float, float], scale: float = 1.0) -> tuple[float, float]:
    return (a[0] + b[0] * scale, a[1] + b[1] * scale)


def draw_jointed_limb(
    draw: ImageDraw.ImageDraw,
    points: list[tuple[float, float]],
    width: int,
    fill: tuple[int, int, int, int],
    outline: tuple[int, int, int, int] | None = None,
) -> None:
    int_points = [(round(x), round(y)) for x, y in points]
    if outline:
        outline_width = width + 4
        draw.line(int_points, fill=outline, width=outline_width, joint="curve")
        radius = outline_width // 2
        for x, y in int_points:
            draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=outline)
    draw.line(int_points, fill=fill, width=width, joint="curve")
    radius = width // 2
    for x, y in int_points:
        draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=fill)


def draw_foot(draw: ImageDraw.ImageDraw, ankle: tuple[float, float], knee: tuple[float, float], width: int) -> None:
    lower = normalized(knee, ankle)
    # The swordsman always faces right. Deriving the foot direction only from
    # the lower leg made fast, crossed poses produce backwards feet or dots.
    # Keep the foot short and forward-facing, with a small amount of the
    # detected leg angle so airborne poses still feel natural.
    vertical_hint = max(-0.22, min(0.22, lower[1] * 0.22))
    foot_direction = normalized((0.0, 0.0), (1.0, vertical_hint))
    foot_length = max(10.0, width * 1.08)
    end = add(ankle, foot_direction, foot_length)
    foot_width = max(5, round(width * 0.68))
    draw_jointed_limb(draw, [ankle, end], foot_width, BLACK, EDGE)


def draw_body(points: list[list[float]]) -> Image.Image:
    image = Image.new("RGBA", CANVAS_SIZE, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    p = [(float(item[0]), float(item[1])) for item in points]

    left_shoulder, right_shoulder = p[5], p[6]
    left_elbow, right_elbow = p[7], p[8]
    left_wrist, right_wrist = p[9], p[10]
    left_hip, right_hip = p[11], p[12]
    left_knee, right_knee = p[13], p[14]
    left_ankle, right_ankle = p[15], p[16]

    shoulder_center = midpoint(left_shoulder, right_shoulder)
    hip_center = midpoint(left_hip, right_hip)
    torso_length = max(28.0, distance(shoulder_center, hip_center))
    body_height = max(distance(shoulder_center, left_ankle), distance(shoulder_center, right_ankle), torso_length * 2.6)
    limb_width = max(8, min(15, round(body_height * 0.065)))
    arm_width = max(7, limb_width - 2)

    # Back limbs first, preserving readable overlap without reintroducing a rig at runtime.
    draw_jointed_limb(draw, [right_hip, right_knee, right_ankle], limb_width, BLACK, EDGE)
    draw_foot(draw, right_ankle, right_knee, limb_width)
    draw_jointed_limb(draw, [right_shoulder, right_elbow, right_wrist], arm_width, BLACK, EDGE)

    torso_axis = normalized(shoulder_center, hip_center)
    side = perpendicular(torso_axis)
    # A narrow, tapered Stick War-style torso. The old shoulder and hip widths
    # made the middle body look muscular in compressed attack poses.
    shoulder_half = max(7.0, min(13.0, distance(left_shoulder, right_shoulder) * 0.26))
    hip_half = max(4.5, min(7.0, shoulder_half * 0.52))
    torso_polygon = [
        add(shoulder_center, side, shoulder_half),
        add(shoulder_center, side, -shoulder_half),
        add(hip_center, side, -hip_half),
        add(hip_center, side, hip_half),
    ]
    draw.polygon(torso_polygon, fill=EDGE)
    inset = 2.0
    inner = [
        add(shoulder_center, side, shoulder_half - inset),
        add(shoulder_center, side, -(shoulder_half - inset)),
        add(hip_center, side, -(hip_half - inset)),
        add(hip_center, side, hip_half - inset),
    ]
    draw.polygon(inner, fill=BLACK)

    draw_jointed_limb(draw, [left_hip, left_knee, left_ankle], limb_width, BLACK, EDGE)
    draw_foot(draw, left_ankle, left_knee, limb_width)
    draw_jointed_limb(draw, [left_shoulder, left_elbow, left_wrist], arm_width, BLACK, EDGE)

    face_points = p[0:5]
    face_center = (
        sum(point[0] for point in face_points) / len(face_points),
        sum(point[1] for point in face_points) / len(face_points),
    )
    # Keep the head compact in the Stick War-inspired proportion.
    head_radius = max(11.0, min(19.0, body_height * 0.083))
    neck_direction = normalized(shoulder_center, face_center)
    # Anchor the head close enough to the shoulders to overlap the neck in
    # every frame. Facial landmarks may jump during motion blur, so they only
    # determine direction, never the final distance from the torso.
    head_center = add(shoulder_center, neck_direction, head_radius * 0.96)
    neck_width = max(5, arm_width - 2)
    draw_jointed_limb(draw, [shoulder_center, head_center], neck_width, BLACK, EDGE)
    x, y = head_center
    r = head_radius
    draw.ellipse((x - r - 2, y - r - 2, x + r + 2, y + r + 2), fill=EDGE)
    draw.ellipse((x - r, y - r, x + r, y + r), fill=BLACK)
    return image


def draw_weapon(points: list[list[float]]) -> Image.Image:
    image = Image.new("RGBA", CANVAS_SIZE, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    p = [(float(item[0]), float(item[1])) for item in points]
    candidates = ((p[7], p[9]), (p[8], p[10]))
    # The sword arm tends to be the straighter, more extended arm in this source sequence.
    elbow, wrist = max(candidates, key=lambda pair: distance(pair[0], pair[1]))
    direction = normalized(elbow, wrist)
    side = perpendicular(direction)
    body_height = max(distance(midpoint(p[5], p[6]), p[15]), distance(midpoint(p[5], p[6]), p[16]))
    blade_length = max(72.0, min(112.0, body_height * 0.54))
    grip_start = add(wrist, direction, -13.0)
    blade_base = add(wrist, direction, 10.0)
    tip = add(blade_base, direction, blade_length)

    draw.line((grip_start, blade_base), fill=GRIP, width=8)
    guard_left = add(wrist, side, 11.0)
    guard_right = add(wrist, side, -11.0)
    draw.line((guard_left, guard_right), fill=STEEL_DARK, width=6)
    blade_side = perpendicular(direction)
    polygon = [
        add(blade_base, blade_side, 4.0),
        add(tip, blade_side, 1.0),
        add(tip, direction, 5.0),
        add(tip, blade_side, -1.0),
        add(blade_base, blade_side, -4.0),
    ]
    draw.polygon(polygon, fill=STEEL_DARK)
    highlight_start = add(blade_base, blade_side, 1.2)
    highlight_end = add(tip, blade_side, 0.5)
    draw.line((highlight_start, highlight_end), fill=STEEL, width=4)
    draw.line((highlight_start, highlight_end), fill=STEEL_LIGHT, width=1)
    return image


def main() -> None:
    pose_data = json.loads(POSE_PATH.read_text(encoding="utf-8"))
    for directory in (BODY_DIR, WEAPON_DIR, COMPOSITE_DIR):
        directory.mkdir(parents=True, exist_ok=True)

    previews: list[Image.Image] = []
    animation_frames: list[Image.Image] = []
    for frame in pose_data["frames"]:
        index = int(frame["frame"]) + 1
        body = draw_body(frame["keypoints"])
        weapon = draw_weapon(frame["keypoints"])
        composite = Image.alpha_composite(weapon, body)
        body.save(BODY_DIR / f"frame_{index:03d}.png")
        weapon.save(WEAPON_DIR / f"frame_{index:03d}.png")
        composite.save(COMPOSITE_DIR / f"frame_{index:03d}.png")

        background = Image.new("RGBA", CANVAS_SIZE, (60, 69, 80, 255))
        background.alpha_composite(composite)
        animation_frames.append(background.convert("RGB").resize((608, 225), Image.Resampling.NEAREST))
        bounds = composite.getbbox() or (0, 0, CANVAS_SIZE[0], CANVAS_SIZE[1])
        left, top, right, bottom = bounds
        crop = background.crop((max(0, left - 24), max(0, top - 24), min(CANVAS_SIZE[0], right + 24), min(CANVAS_SIZE[1], bottom + 24)))
        crop.thumbnail((292, 210), Image.Resampling.NEAREST)
        cell = Image.new("RGB", (304, 236), (24, 27, 32))
        cell.paste(crop.convert("RGB"), ((304 - crop.width) // 2, 22 + (210 - crop.height) // 2))
        ImageDraw.Draw(cell).text((6, 4), f"{index:02d}", fill=(255, 255, 255))
        previews.append(cell)

    columns = 4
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
    print(f"Rendered {len(previews)} transparent body, weapon and composite frames at 25 FPS")
    print(CONTACT_SHEET)
    print(PREVIEW_GIF)


if __name__ == "__main__":
    main()
