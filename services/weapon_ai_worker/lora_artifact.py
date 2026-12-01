from __future__ import annotations

import hashlib
import json
import re
from dataclasses import dataclass
from pathlib import Path

from .lora_training import MODEL_ID


WEIGHTS_FILE_NAME = "pytorch_lora_weights.safetensors"
_IDENTIFIER_PATTERN = re.compile(r"^[a-z0-9][a-z0-9._-]{2,63}$")
_TRIGGER_PATTERN = re.compile(r"^[a-z][a-z0-9_]{2,31}$")


@dataclass(frozen=True)
class LoraArtifact:
    identifier: str
    directory: Path
    weights_path: Path
    trigger_token: str
    weights_sha256: str
    completed_steps: int


def load_lora_artifact(directory: Path) -> LoraArtifact:
    root = directory.resolve()
    if not root.is_dir() or root.is_symlink():
        raise ValueError("LoRA directory does not exist or is not a regular directory.")
    if not _IDENTIFIER_PATTERN.fullmatch(root.name):
        raise ValueError("LoRA directory name is not a safe identifier.")

    report_path = root / "training-report.json"
    weights_path = root / WEIGHTS_FILE_NAME
    if not report_path.is_file() or report_path.is_symlink():
        raise ValueError("LoRA training report is missing.")
    if not weights_path.is_file() or weights_path.is_symlink():
        raise ValueError("LoRA weights are missing.")
    try:
        report = json.loads(report_path.read_text(encoding="utf-8"))
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exception:
        raise ValueError("LoRA training report is invalid.") from exception
    if not isinstance(report, dict) or report.get("formatVersion") != 1:
        raise ValueError("LoRA training report version is unsupported.")
    if report.get("baseModel") != MODEL_ID:
        raise ValueError("LoRA was trained for a different base model.")
    if report.get("weights") != WEIGHTS_FILE_NAME:
        raise ValueError("LoRA report references an unexpected weights file.")

    trigger_token = report.get("triggerToken")
    if not isinstance(trigger_token, str) or not _TRIGGER_PATTERN.fullmatch(trigger_token):
        raise ValueError("LoRA report contains an invalid trigger token.")
    completed_steps = report.get("completedSteps")
    max_steps = report.get("maxTrainSteps")
    if (
        not isinstance(completed_steps, int)
        or isinstance(completed_steps, bool)
        or completed_steps < 1
        or completed_steps != max_steps
    ):
        raise ValueError("LoRA training run is incomplete.")

    size = weights_path.stat().st_size
    if report.get("weightsBytes") != size or not 1024 <= size <= 256 * 1024 * 1024:
        raise ValueError("LoRA weights size does not match the training report.")
    digest = hashlib.sha256(weights_path.read_bytes()).hexdigest()
    if report.get("weightsSha256") != digest:
        raise ValueError("LoRA weights hash does not match the training report.")

    return LoraArtifact(
        identifier=root.name,
        directory=root,
        weights_path=weights_path,
        trigger_token=trigger_token,
        weights_sha256=digest,
        completed_steps=completed_steps,
    )
