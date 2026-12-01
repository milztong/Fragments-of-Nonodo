from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageSequence

from build_ffbe_card_preview import load_font, parse_frame_range, remove_matte


CANVAS_SIZE = (640, 360)
CLIP_LABELS = ("VORBEREITUNG", "ANGRIFF", "ABSCHLUSS")


def read_frames(path: Path) -> tuple[list[Image.Image], list[int]]:
    with Image.open(path) as source:
        default_duration = int(source.info.get("duration", 80))
        frames = [frame.copy() for frame in ImageSequence.Iterator(source)]
        durations = [int(frame.info.get("duration", default_duration)) for frame in frames]
    return frames, durations


def place_sprite(
    canvas: Image.Image,
    sprite: Image.Image,
    foot_position: tuple[int, int],
    source_anchor: tuple[float, int],
    mirror: bool = False,
    flash: bool = False,
) -> None:
    prepared = remove_matte(sprite).resize(
        (sprite.width * 2, sprite.height * 2),
        Image.Resampling.NEAREST,
    )
    if mirror:
        prepared = prepared.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        anchor_x = sprite.width - source_anchor[0]
    else:
        anchor_x = source_anchor[0]
    if flash:
        alpha = prepared.getchannel("A")
        white = Image.new("RGBA", prepared.size, (255, 244, 210, 255))
        white.putalpha(alpha)
        prepared = white
    position = (
        round(foot_position[0] - anchor_x * 2),
        round(foot_position[1] - source_anchor[1] * 2),
    )
    canvas.alpha_composite(prepared, position)


def animation_anchor(frames: list[Image.Image]) -> tuple[float, int]:
    first_bounds = remove_matte(frames[0]).getbbox()
    if first_bounds is None:
        raise ValueError("Animation has no visible pixels.")
    left, _, right, bottom = first_bounds
    return ((left + right) / 2, bottom)


def stage(title: str, clip_label: str, impact: bool) -> Image.Image:
    canvas = Image.new("RGBA", CANVAS_SIZE, (10, 15, 27, 255))
    draw = ImageDraw.Draw(canvas)
    for y in range(CANVAS_SIZE[1]):
        blend = y / CANVAS_SIZE[1]
        draw.line(
            (0, y, CANVAS_SIZE[0], y),
            fill=(10 + int(14 * blend), 15 + int(12 * blend), 27 + int(18 * blend), 255),
        )
    if impact:
        draw.ellipse((402, 130, 560, 285), fill=(255, 105, 48, 45))
    draw.ellipse((75, 285, 565, 326), fill=(0, 0, 0, 95))
    draw.line((55, 304, 585, 304), fill=(91, 110, 145, 180), width=2)
    draw.text((24, 18), title, font=load_font(24), fill=(255, 226, 123, 255))
    label_font = load_font(17)
    box = draw.textbbox((0, 0), clip_label, font=label_font)
    label_width = box[2] - box[0]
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


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--title", default="RAIN - FEUERKLINGE")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--ranges", nargs=3, default=(":", ":", ":"))
    parser.add_argument("--impact-frame", type=int)
    parser.add_argument("--impact-frames", default="")
    parser.add_argument("--impact-duration", type=int, default=4)
    parser.add_argument("--root-offsets", default="")
    parser.add_argument("--final-root-offsets", default="")
    parser.add_argument("--defender-idle", type=Path, required=True)
    parser.add_argument("--defender-hit", type=Path, required=True)
    parser.add_argument("inputs", type=Path, nargs=3)
    arguments = parser.parse_args()

    attacker_frames: list[Image.Image] = []
    attacker_durations: list[int] = []
    clip_indices: list[int] = []
    attacker_anchors: list[tuple[float, int]] = []
    attacker_offsets: list[int] = []
    final_root_offsets = (
        [int(value) for value in arguments.final_root_offsets.split(",")]
        if arguments.final_root_offsets
        else []
    )
    for clip_index, input_path in enumerate(arguments.inputs):
        frames, durations = read_frames(input_path)
        selected = parse_frame_range(arguments.ranges[clip_index], len(frames))
        selected_frames = [frames[index] for index in selected]
        anchor = animation_anchor(selected_frames)
        if clip_index == 2 and final_root_offsets and len(final_root_offsets) != len(selected_frames):
            raise ValueError("Final root offsets must match the selected final clip frames.")
        for offset, frame in enumerate(selected_frames):
            source_index = selected.start + offset
            attacker_frames.append(frame)
            attacker_durations.append(durations[source_index])
            clip_indices.append(clip_index)
            attacker_anchors.append(anchor)
            attacker_offsets.append(
                final_root_offsets[offset]
                if clip_index == 2 and final_root_offsets
                else 0
            )

    idle_frames, _ = read_frames(arguments.defender_idle)
    hit_frames, _ = read_frames(arguments.defender_hit)
    idle_anchor = animation_anchor(idle_frames)
    hit_anchor = animation_anchor(hit_frames)
    rendered: list[Image.Image] = []
    impact_starts = (
        [int(value) for value in arguments.impact_frames.split(",")]
        if arguments.impact_frames
        else ([arguments.impact_frame] if arguments.impact_frame is not None else [])
    )
    if not impact_starts:
        raise ValueError("At least one impact frame is required.")
    if arguments.impact_duration <= 0:
        raise ValueError("Impact duration must be greater than zero.")

    if arguments.root_offsets:
        full_root_offsets = [int(value) for value in arguments.root_offsets.split(",")]
        if len(full_root_offsets) != len(attacker_frames):
            raise ValueError("Root offsets must match the complete rendered timeline.")
        attacker_offsets = full_root_offsets

    for index, attacker in enumerate(attacker_frames):
        active_impact = next(
            (
                start
                for start in impact_starts
                if start <= index < start + arguments.impact_duration
            ),
            None,
        )
        impact = active_impact is not None
        canvas = stage(arguments.title, CLIP_LABELS[clip_indices[index]], impact)
        place_sprite(
            canvas,
            attacker,
            (205 + attacker_offsets[index], 304),
            attacker_anchors[index],
            mirror=True,
        )

        if impact:
            defender = hit_frames[(index - active_impact) % len(hit_frames)]
            shake = 8 if index % 2 == 0 else -5
            place_sprite(
                canvas,
                defender,
                (440 + shake, 304),
                hit_anchor,
                flash=index in impact_starts,
            )
        else:
            defender = idle_frames[index % len(idle_frames)]
            place_sprite(canvas, defender, (440, 304), idle_anchor)
        rendered.append(canvas)

    attacker_durations[-1] += 180
    arguments.output.parent.mkdir(parents=True, exist_ok=True)
    rendered[0].save(
        arguments.output,
        save_all=True,
        append_images=rendered[1:],
        duration=attacker_durations,
        loop=0,
        disposal=2,
        optimize=False,
    )


if __name__ == "__main__":
    main()
