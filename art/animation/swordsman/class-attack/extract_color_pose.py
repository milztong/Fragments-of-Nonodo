from __future__ import annotations

import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


ROOT = Path(__file__).parent
SOURCE = ROOT / "reference-native-25fps"
OUTPUT_JSON = ROOT / "video-pose-25fps.json"
OUTPUT_DEBUG = ROOT / "color-pose-debug.png"
TARGET_SIZE = (1216, 450)
ACTION_BOUNDS = (340, 150, 1580, 950)

COCO_EDGES = (
    (0, 1), (0, 2), (1, 3), (2, 4),
    (5, 6), (5, 7), (7, 9), (6, 8), (8, 10),
    (5, 11), (6, 12), (11, 12),
    (11, 13), (13, 15), (12, 14), (14, 16),
)


def unit(vector: np.ndarray) -> np.ndarray:
    length = float(np.linalg.norm(vector))
    if length < 0.001:
        return np.asarray([1.0, 0.0], dtype=np.float32)
    return vector / length


def two_extremes(points: np.ndarray, head: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    distances = np.linalg.norm(points - head, axis=1)
    candidates = points[distances >= np.percentile(distances, 68)]
    if len(candidates) < 2:
        candidates = points
    first = candidates[np.argmax(np.linalg.norm(candidates - candidates.mean(axis=0), axis=1))]
    second = candidates[np.argmax(np.linalg.norm(candidates - first, axis=1))]
    centers = np.stack([first, second]).astype(np.float32)
    for _ in range(8):
        distance_matrix = np.linalg.norm(candidates[:, None, :] - centers[None, :, :], axis=2)
        labels = distance_matrix.argmin(axis=1)
        for cluster in range(2):
            selected = candidates[labels == cluster]
            if len(selected):
                centers[cluster] = selected.mean(axis=0)
    return centers[0], centers[1]


def weapon_direction(white_points: np.ndarray, shoulder: np.ndarray, fallback: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    if len(white_points) < 8:
        return shoulder.copy(), unit(fallback)
    distances = np.linalg.norm(white_points - shoulder, axis=1)
    base = white_points[np.argmin(distances)]
    local = white_points[np.linalg.norm(white_points - base, axis=1) < 115.0]
    if len(local) < 5:
        local = white_points[np.argsort(distances)[: min(40, len(white_points))]]
    centered = local - local.mean(axis=0)
    covariance = centered.T @ centered
    _, vectors = np.linalg.eigh(covariance)
    direction = unit(vectors[:, -1])
    if np.dot(local.mean(axis=0) - shoulder, direction) < 0:
        direction = -direction
    return base.astype(np.float32), direction.astype(np.float32)


def pose_from_frame(path: Path, previous_head: np.ndarray | None) -> tuple[np.ndarray, np.ndarray]:
    image = np.asarray(Image.open(path).convert("RGB"), dtype=np.int16)
    red, green, blue = image[:, :, 0], image[:, :, 1], image[:, :, 2]
    x0, y0, x1, y1 = ACTION_BOUNDS
    allowed = np.zeros(red.shape, dtype=bool)
    allowed[y0:y1, x0:x1] = True

    white = allowed & (red > 170) & (green > 170) & (blue > 170) & ((np.maximum.reduce([red, green, blue]) - np.minimum.reduce([red, green, blue])) < 35)
    saturation = np.maximum.reduce([red, green, blue]) - np.minimum.reduce([red, green, blue])
    body = allowed & (saturation > 28) & ~white
    warm_head = body & (red > 150) & (green > 100) & (green < 195) & (blue < 125) & ((red - green) > 20)
    legs = body & (red > 140) & (green < 105) & (blue < 105)

    body_y, body_x = np.where(body)
    body_points = np.column_stack([body_x, body_y]).astype(np.float32)
    leg_y, leg_x = np.where(legs)
    leg_points = np.column_stack([leg_x, leg_y]).astype(np.float32)
    head_y, head_x = np.where(warm_head)
    head_points = np.column_stack([head_x, head_y]).astype(np.float32)
    white_y, white_x = np.where(white)
    white_points = np.column_stack([white_x, white_y]).astype(np.float32)

    if len(body_points) == 0:
        raise RuntimeError(f"No fighter pixels found in {path}")
    if len(head_points):
        head = np.median(head_points, axis=0).astype(np.float32)
    elif previous_head is not None:
        head = previous_head.copy()
    else:
        head = body_points.mean(axis=0)

    if len(leg_points) >= 2:
        ankle_a, ankle_b = two_extremes(leg_points, head)
    else:
        axis = np.asarray([0.0, 1.0], dtype=np.float32)
        ankle_a, ankle_b = head + axis * 130 + (-18, 0), head + axis * 130 + (18, 0)

    ankle_mid = (ankle_a + ankle_b) / 2.0
    body_axis = unit(ankle_mid - head)
    body_length = float(np.clip(np.linalg.norm(ankle_mid - head), 105.0, 230.0))
    side = np.asarray([-body_axis[1], body_axis[0]], dtype=np.float32)
    shoulder_center = head + body_axis * (body_length * 0.19)
    hip_center = head + body_axis * (body_length * 0.48)
    shoulder_half = np.clip(body_length * 0.065, 8.0, 14.0)
    hip_half = shoulder_half * 0.50

    sword_base, sword_axis = weapon_direction(white_points, shoulder_center, -side)
    maximum_reach = body_length * 0.54
    reach = sword_base - shoulder_center
    if np.linalg.norm(reach) > maximum_reach:
        sword_base = shoulder_center + unit(reach) * maximum_reach
    wrist_center = sword_base - sword_axis * 5.0

    points = np.zeros((17, 2), dtype=np.float32)
    points[0] = head
    points[1] = head - side * 3.0
    points[2] = head + side * 3.0
    points[3] = head - side * 5.0 + body_axis * 2.0
    points[4] = head + side * 5.0 + body_axis * 2.0
    points[5] = shoulder_center - side * shoulder_half
    points[6] = shoulder_center + side * shoulder_half
    points[11] = hip_center - side * hip_half
    points[12] = hip_center + side * hip_half

    # Both hands follow the two-handed hilt; opposite elbow bends create depth.
    points[9] = wrist_center - sword_axis * 5.5
    points[10] = wrist_center + sword_axis * 5.5
    bend = side * np.clip(body_length * 0.10, 11.0, 20.0)
    points[7] = (points[5] + points[9]) / 2.0 + bend
    points[8] = (points[6] + points[10]) / 2.0 - bend

    if np.dot(ankle_a - hip_center, side) <= np.dot(ankle_b - hip_center, side):
        left_ankle, right_ankle = ankle_a, ankle_b
    else:
        left_ankle, right_ankle = ankle_b, ankle_a
    points[15], points[16] = left_ankle, right_ankle
    # Keep both knees visibly articulated. A shallow offset made the thigh and
    # shin collapse into one straight line, especially during upright poses.
    knee_bend = side * np.clip(body_length * 0.12, 15.0, 27.0)
    points[13] = (points[11] + left_ankle) / 2.0 - knee_bend
    points[14] = (points[12] + right_ankle) / 2.0 + knee_bend
    return points, head


def smooth(poses: np.ndarray) -> np.ndarray:
    result = poses.copy()
    weights = np.asarray([1.0, 2.0, 3.0, 2.0, 1.0], dtype=np.float32)
    for index in range(len(poses)):
        start, end = max(0, index - 2), min(len(poses), index + 3)
        local_weights = weights[start - index + 2 : end - index + 2]
        result[index] = np.average(poses[start:end], axis=0, weights=local_weights)
    return result


def fit_to_canvas(poses: np.ndarray) -> tuple[np.ndarray, dict[str, object]]:
    left, right = np.percentile(poses[:, :, 0], (1, 99))
    top, bottom = np.percentile(poses[:, :, 1], (1, 99))
    scale = min(1060.0 / max(1.0, right - left), 370.0 / max(1.0, bottom - top))
    center = np.asarray([(left + right) / 2.0, (top + bottom) / 2.0], dtype=np.float32)
    target = np.asarray([TARGET_SIZE[0] / 2.0, TARGET_SIZE[1] / 2.0], dtype=np.float32)
    fitted = (poses - center) * scale + target
    transform = {
        "scale": float(scale),
        "source_center": center.tolist(),
        "target_center": target.tolist(),
        "target_size": list(TARGET_SIZE),
    }
    return fitted, transform


def main() -> None:
    paths = sorted(SOURCE.glob("frame_*.png"))
    raw: list[np.ndarray] = []
    previous_head = None
    for path in paths:
        pose, previous_head = pose_from_frame(path, previous_head)
        raw.append(pose)
    poses, transform = fit_to_canvas(smooth(np.stack(raw)))
    records = [
        {
            "frame": index,
            "source": path.name,
            "keypoints": pose.tolist(),
            "scores": [1.0] * 17,
        }
        for index, (path, pose) in enumerate(zip(paths, poses))
    ]
    OUTPUT_JSON.write_text(
        json.dumps({"fps": 25, "transform": transform, "frames": records}, indent=2),
        encoding="utf-8",
    )

    sample_indices = np.linspace(0, len(records) - 1, 25, dtype=int)
    sheet = Image.new("RGB", (5 * 304, 5 * 180), (24, 27, 32))
    for cell_index, frame_index in enumerate(sample_indices):
        cell = Image.new("RGB", (304, 180), (60, 69, 80))
        draw = ImageDraw.Draw(cell)
        points = poses[frame_index].copy()
        points[:, 0] = points[:, 0] * 0.24 + 6
        points[:, 1] = points[:, 1] * 0.36 + 6
        for a, b in COCO_EDGES:
            draw.line((*points[a], *points[b]), fill=(0, 255, 255), width=3)
        for x, y in points:
            draw.ellipse((x - 3, y - 3, x + 3, y + 3), fill=(255, 40, 160))
        draw.text((6, 5), f"{frame_index + 1:03d}", fill=(255, 255, 255))
        sheet.paste(cell, ((cell_index % 5) * 304, (cell_index // 5) * 180))
    sheet.save(OUTPUT_DEBUG)
    print(f"Saved {len(records)} color-tracked poses at 25 FPS")
    print(OUTPUT_JSON)
    print(OUTPUT_DEBUG)


if __name__ == "__main__":
    main()
