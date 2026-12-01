from __future__ import annotations

import json
import os
from pathlib import Path

import numpy as np
import torch
from PIL import Image, ImageDraw
from transformers import AutoProcessor, VitPoseForPoseEstimation


ROOT = Path(__file__).parent
SOURCE = ROOT / "reference-native-25fps"
OUTPUT_JSON = ROOT / "video-pose-25fps.json"
OUTPUT_DEBUG = ROOT / "video-pose-debug.png"
MODEL_NAME = "usyd-community/vitpose-base"
BACKGROUND = np.array([60, 69, 80], dtype=np.int16)

COCO_EDGES = (
    (0, 1), (0, 2), (1, 3), (2, 4),
    (5, 6), (5, 7), (7, 9), (6, 8), (8, 10),
    (5, 11), (6, 12), (11, 12),
    (11, 13), (13, 15), (12, 14), (14, 16),
)


def person_box(image: Image.Image) -> list[float]:
    array = np.asarray(image.convert("RGB")).astype(np.int16)
    distance = np.abs(array - BACKGROUND).sum(axis=2)
    red = (array[:, :, 0] > 70) & (array[:, :, 0] > array[:, :, 1] * 1.35) & (array[:, :, 0] > array[:, :, 2] * 1.15)
    red_y, red_x = np.where(red)
    if len(red_x) == 0:
        return [0.0, 0.0, float(image.width), float(image.height)]

    red_left, red_right = int(red_x.min()), int(red_x.max())
    red_top, red_bottom = int(red_y.min()), int(red_y.max())
    red_width = max(25, red_right - red_left + 1)
    red_height = max(35, red_bottom - red_top + 1)
    center_x = (red_left + red_right) / 2

    # The bright sword/trails and the flat ground shadow are intentionally ignored.
    foreground = distance > 32
    search_left = max(0, int(center_x - red_width * 2.1))
    search_right = min(image.width, int(center_x + red_width * 2.1))
    search_top = max(0, int(red_top - red_height * 0.55))
    search_bottom = min(image.height, int(red_bottom + red_height * 2.7))
    region = foreground[search_top:search_bottom, search_left:search_right]
    ys, xs = np.where(region)
    if len(xs) == 0:
        left, right, top, bottom = red_left, red_right, red_top, red_bottom
    else:
        left = search_left + int(xs.min())
        right = search_left + int(xs.max())
        top = search_top + int(ys.min())
        bottom = search_top + int(ys.max())

    # Keep a human-like aspect ratio and enough context for the estimator.
    width = max(90, right - left + 1)
    height = max(150, bottom - top + 1)
    pad_x = width * 0.18
    pad_y = height * 0.12
    left = max(0.0, left - pad_x)
    top = max(0.0, top - pad_y)
    right = min(float(image.width), right + pad_x)
    bottom = min(float(image.height), bottom + pad_y)
    return [left, top, right - left, bottom - top]


def to_serializable(result: dict) -> dict:
    keypoints = result["keypoints"]
    scores = result["scores"]
    if hasattr(keypoints, "detach"):
        keypoints = keypoints.detach().cpu().tolist()
    if hasattr(scores, "detach"):
        scores = scores.detach().cpu().tolist()
    return {"keypoints": keypoints, "scores": scores}


def main() -> None:
    os.environ.setdefault("HF_HOME", str(ROOT.parents[2] / ".model-cache" / "huggingface"))
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    processor = AutoProcessor.from_pretrained(MODEL_NAME, local_files_only=True)
    model = VitPoseForPoseEstimation.from_pretrained(MODEL_NAME, local_files_only=True).to(device).eval()

    frames = sorted(SOURCE.glob("frame_*.png"))
    records: list[dict] = []
    debug_cells: list[Image.Image] = []
    for frame_index, path in enumerate(frames):
        image = Image.open(path).convert("RGB")
        box = person_box(image)
        inputs = processor(image, boxes=[[box]], return_tensors="pt")
        inputs = {key: value.to(device) if hasattr(value, "to") else value for key, value in inputs.items()}
        with torch.no_grad():
            outputs = model(**inputs)
        poses = processor.post_process_pose_estimation(
            outputs,
            boxes=[[box]],
        )[0]
        pose = to_serializable(poses[0]) if poses else {"keypoints": [], "scores": []}
        records.append({"frame": frame_index, "source": path.name, "box": box, **pose})

        preview = image.copy()
        draw = ImageDraw.Draw(preview)
        left, top, width, height = box
        draw.rectangle((left, top, left + width, top + height), outline=(255, 180, 0), width=2)
        points = pose["keypoints"]
        scores = pose["scores"]
        for a, b in COCO_EDGES:
            if len(points) > max(a, b) and scores[a] >= 0.12 and scores[b] >= 0.12:
                draw.line((points[a][0], points[a][1], points[b][0], points[b][1]), fill=(0, 255, 255), width=4)
        for point, score in zip(points, scores):
            if score >= 0.12:
                x, y = point[:2]
                draw.ellipse((x - 4, y - 4, x + 4, y + 4), fill=(255, 40, 160))
        crop_left = max(0, int(left - 30))
        crop_top = max(0, int(top - 30))
        crop_right = min(image.width, int(left + width + 30))
        crop_bottom = min(image.height, int(top + height + 30))
        crop = preview.crop((crop_left, crop_top, crop_right, crop_bottom))
        crop.thumbnail((290, 210), Image.Resampling.NEAREST)
        cell = Image.new("RGB", (304, 236), (24, 27, 32))
        cell.paste(crop, ((304 - crop.width) // 2, 22 + (210 - crop.height) // 2))
        ImageDraw.Draw(cell).text((6, 4), f"{frame_index + 1:02d}", fill=(255, 255, 255))
        debug_cells.append(cell)

    OUTPUT_JSON.write_text(json.dumps({"fps": 25, "frames": records}, indent=2), encoding="utf-8")
    columns = 4
    rows = (len(debug_cells) + columns - 1) // columns
    sheet = Image.new("RGB", (columns * 304, rows * 236), (24, 27, 32))
    for index, cell in enumerate(debug_cells):
        sheet.paste(cell, ((index % columns) * 304, (index // columns) * 236))
    sheet.save(OUTPUT_DEBUG)
    print(f"Saved {len(records)} poses to {OUTPUT_JSON}")
    print(OUTPUT_DEBUG)


if __name__ == "__main__":
    main()
