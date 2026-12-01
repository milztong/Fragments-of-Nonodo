from __future__ import annotations

import json
import os
from pathlib import Path

import numpy as np
import torch
from PIL import Image, ImageDraw
from transformers import AutoProcessor, VitPoseForPoseEstimation


ROOT = Path(__file__).parent
PROJECT_ROOT = ROOT.parents[3]
SOURCE = ROOT / "reference-native-25fps"
OUTPUT_JSON = ROOT / "video-pose-25fps.json"
OUTPUT_DEBUG = ROOT / "video-pose-debug.png"
MODEL_NAME = "usyd-community/vitpose-base"
TARGET_SIZE = (1216, 450)

COCO_EDGES = (
    (0, 1), (0, 2), (1, 3), (2, 4),
    (5, 6), (5, 7), (7, 9), (6, 8), (8, 10),
    (5, 11), (6, 12), (11, 12),
    (11, 13), (13, 15), (12, 14), (14, 16),
)


def person_box(image: Image.Image) -> list[float]:
    """Find the red/orange fighter while ignoring the web page and sword trails."""
    array = np.asarray(image.convert("RGB")).astype(np.int16)
    red = (
        (array[:, :, 0] > 140)
        & (array[:, :, 1] < 100)
        & (array[:, :, 2] < 100)
    )

    # The capture contains a header and a caption below the animation.
    red[:95, :] = False
    red[960:, :] = False
    red[:, 1600:] = False
    ys, xs = np.where(red)
    if len(xs) == 0:
        return [500.0, 250.0, 420.0, 650.0]

    left, right = float(xs.min()), float(xs.max())
    top, bottom = float(ys.min()), float(ys.max())
    width = max(54.0, right - left + 1.0)
    height = max(105.0, bottom - top + 1.0)
    center_x = (left + right) / 2.0
    center_y = (top + bottom) / 2.0

    # Give VitPose human context but keep the bright sword outside most boxes.
    box_width = max(145.0, width * 2.05)
    box_height = max(230.0, height * 1.85)
    box_left = max(0.0, center_x - box_width / 2.0)
    box_top = max(90.0, center_y - box_height * 0.48)
    box_right = min(float(image.width), box_left + box_width)
    box_bottom = min(960.0, box_top + box_height)
    return [box_left, box_top, box_right - box_left, box_bottom - box_top]


def serializable_pose(result: dict | None) -> tuple[np.ndarray, np.ndarray]:
    if result is None:
        return np.full((17, 2), np.nan, dtype=np.float32), np.zeros(17, dtype=np.float32)
    points = result["keypoints"]
    scores = result["scores"]
    if hasattr(points, "detach"):
        points = points.detach().cpu().numpy()
    if hasattr(scores, "detach"):
        scores = scores.detach().cpu().numpy()
    return np.asarray(points, dtype=np.float32)[:, :2], np.asarray(scores, dtype=np.float32)


def repair_and_smooth(poses: np.ndarray, scores: np.ndarray) -> np.ndarray:
    frame_numbers = np.arange(len(poses), dtype=np.float32)
    repaired = poses.copy()
    for joint in range(17):
        reliable = (scores[:, joint] >= 0.10) & np.isfinite(poses[:, joint, 0])
        if reliable.sum() < 2:
            reliable = np.isfinite(poses[:, joint, 0])
        if reliable.sum() == 0:
            continue
        for axis in range(2):
            repaired[:, joint, axis] = np.interp(
                frame_numbers,
                frame_numbers[reliable],
                poses[reliable, joint, axis],
            )

    # White sword crescents occasionally look like very long arms to VitPose.
    # Replace those isolated jumps with the local median before smoothing.
    for index in range(len(repaired)):
        start = max(0, index - 2)
        end = min(len(repaired), index + 3)
        local_median = np.median(repaired[start:end], axis=0)
        jumps = np.linalg.norm(repaired[index] - local_median, axis=1) > 90.0
        repaired[index, jumps] = local_median[jumps]

    # A short weighted filter removes estimator shimmer without erasing fast hits.
    smoothed = repaired.copy()
    weights = np.asarray([1.0, 2.0, 3.0, 2.0, 1.0], dtype=np.float32)
    for index in range(len(repaired)):
        start = max(0, index - 2)
        end = min(len(repaired), index + 3)
        local = repaired[start:end]
        local_weights = weights[start - index + 2 : end - index + 2]
        smoothed[index] = np.average(local, axis=0, weights=local_weights)

    # Enforce stable 2D limb proportions. Several consecutive trail-heavy
    # frames can fool a temporal median, but an upper/lower limb cannot grow.
    limb_bones = ((5, 7), (7, 9), (6, 8), (8, 10), (11, 13), (13, 15), (12, 14), (14, 16))
    for parent, child in limb_bones:
        lengths = np.linalg.norm(smoothed[:, child] - smoothed[:, parent], axis=1)
        target = float(np.median(lengths))
        maximum = target * 1.65
        for index, length in enumerate(lengths):
            if length <= maximum or length < 0.001:
                continue
            direction = (smoothed[index, child] - smoothed[index, parent]) / length
            smoothed[index, child] = smoothed[index, parent] + direction * target
    return smoothed


def fit_to_game_canvas(poses: np.ndarray) -> np.ndarray:
    xs = poses[:, :, 0]
    ys = poses[:, :, 1]
    left, right = float(np.nanpercentile(xs, 1)), float(np.nanpercentile(xs, 99))
    top, bottom = float(np.nanpercentile(ys, 1)), float(np.nanpercentile(ys, 99))
    span_x = max(1.0, right - left)
    span_y = max(1.0, bottom - top)
    scale = min(1040.0 / span_x, 360.0 / span_y)
    center_x = (left + right) / 2.0
    center_y = (top + bottom) / 2.0
    fitted = poses.copy()
    fitted[:, :, 0] = (poses[:, :, 0] - center_x) * scale + TARGET_SIZE[0] / 2.0
    fitted[:, :, 1] = (poses[:, :, 1] - center_y) * scale + TARGET_SIZE[1] / 2.0
    return fitted


def main() -> None:
    cache_dir = PROJECT_ROOT / ".model-cache" / "huggingface"
    os.environ["HF_HOME"] = str(cache_dir)
    snapshots = cache_dir / "hub" / "models--usyd-community--vitpose-base" / "snapshots"
    local_model = next(path for path in snapshots.iterdir() if (path / "config.json").exists())
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    processor = AutoProcessor.from_pretrained(local_model, local_files_only=True)
    model = VitPoseForPoseEstimation.from_pretrained(
        local_model,
        local_files_only=True,
    ).to(device).eval()

    paths = sorted(SOURCE.glob("frame_*.png"))
    raw_poses: list[np.ndarray] = []
    raw_scores: list[np.ndarray] = []
    boxes: list[list[float]] = []
    for path in paths:
        image = Image.open(path).convert("RGB")
        box = person_box(image)
        inputs = processor(image, boxes=[[box]], return_tensors="pt")
        inputs = {key: value.to(device) if hasattr(value, "to") else value for key, value in inputs.items()}
        with torch.no_grad():
            outputs = model(**inputs)
        detected = processor.post_process_pose_estimation(outputs, boxes=[[box]])[0]
        pose, score = serializable_pose(detected[0] if detected else None)
        left, top, width, height = box
        pad_x, pad_y = width * 0.08, height * 0.08
        inside = (
            (pose[:, 0] >= left - pad_x)
            & (pose[:, 0] <= left + width + pad_x)
            & (pose[:, 1] >= top - pad_y)
            & (pose[:, 1] <= top + height + pad_y)
        )
        pose[~inside] = np.nan
        score[~inside] = 0.0
        raw_poses.append(pose)
        raw_scores.append(score)
        boxes.append(box)

    poses = fit_to_game_canvas(repair_and_smooth(np.stack(raw_poses), np.stack(raw_scores)))
    records = []
    for index, (path, box, pose, score) in enumerate(zip(paths, boxes, poses, raw_scores)):
        records.append({
            "frame": index,
            "source": path.name,
            "box": box,
            "keypoints": pose.tolist(),
            "scores": score.tolist(),
        })
    OUTPUT_JSON.write_text(json.dumps({"fps": 25, "frames": records}, indent=2), encoding="utf-8")

    # A compact pose-only sheet makes bad frame transitions easy to spot.
    sample_indices = np.linspace(0, len(records) - 1, 25, dtype=int)
    cells: list[Image.Image] = []
    for index in sample_indices:
        cell = Image.new("RGB", (304, 180), (60, 69, 80))
        draw = ImageDraw.Draw(cell)
        points = poses[index].copy()
        points[:, 0] = points[:, 0] * 0.24 + 6
        points[:, 1] = points[:, 1] * 0.36 + 6
        for a, b in COCO_EDGES:
            draw.line((*points[a], *points[b]), fill=(0, 255, 255), width=3)
        for x, y in points:
            draw.ellipse((x - 3, y - 3, x + 3, y + 3), fill=(255, 40, 160))
        draw.text((6, 5), f"{index + 1:03d}", fill=(255, 255, 255))
        cells.append(cell)
    sheet = Image.new("RGB", (5 * 304, 5 * 180), (24, 27, 32))
    for index, cell in enumerate(cells):
        sheet.paste(cell, ((index % 5) * 304, (index // 5) * 180))
    sheet.save(OUTPUT_DEBUG)
    print(f"Saved {len(records)} class-attack poses at 25 FPS")
    print(OUTPUT_JSON)
    print(OUTPUT_DEBUG)


if __name__ == "__main__":
    main()
