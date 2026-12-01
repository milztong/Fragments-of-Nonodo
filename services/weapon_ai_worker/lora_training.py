from __future__ import annotations

import hashlib
import json
import re
from dataclasses import dataclass
from pathlib import Path


TRAINING_FORMAT_VERSION = 1
MODEL_ID = "stabilityai/stable-diffusion-xl-base-1.0"
VAE_MODEL_ID = "madebyollin/sdxl-vae-fp16-fix"
_TRIGGER_PATTERN = re.compile(r"^[a-z][a-z0-9_]{2,31}$")


@dataclass(frozen=True)
class TrainingSample:
    image_path: Path
    caption: str
    weapon_class: str
    image_sha256: str


@dataclass(frozen=True)
class LoraTrainingSettings:
    dataset_directories: tuple[Path, ...]
    output_directory: Path
    feature_cache_directory: Path
    max_train_steps: int = 800
    checkpoint_steps: int = 100
    gradient_accumulation_steps: int = 1
    learning_rate: float = 1e-4
    rank: int = 8
    seed: int = 1701
    snr_gamma: float = 5.0
    max_samples: int | None = None
    resume: bool = False

    def __post_init__(self) -> None:
        if not self.dataset_directories:
            raise ValueError("At least one prepared dataset directory is required.")
        if not 1 <= self.max_train_steps <= 100_000:
            raise ValueError("max_train_steps must be between 1 and 100000.")
        if not 1 <= self.checkpoint_steps <= self.max_train_steps:
            raise ValueError("checkpoint_steps must be within the training run.")
        if not 1 <= self.gradient_accumulation_steps <= 64:
            raise ValueError("gradient_accumulation_steps must be between 1 and 64.")
        if not 1e-6 <= self.learning_rate <= 1e-2:
            raise ValueError("learning_rate is outside the supported range.")
        if self.rank not in {2, 4, 8, 16, 32, 64}:
            raise ValueError("rank must be one of 2, 4, 8, 16, 32 or 64.")
        if self.snr_gamma <= 0:
            raise ValueError("snr_gamma must be positive.")
        if self.max_samples is not None and self.max_samples < 1:
            raise ValueError("max_samples must be positive when provided.")


@dataclass(frozen=True)
class LoraTrainingPlan:
    settings: LoraTrainingSettings
    samples: tuple[TrainingSample, ...]
    dataset_fingerprint: str
    trigger_token: str

    def public_record(self) -> dict[str, object]:
        return {
            "formatVersion": TRAINING_FORMAT_VERSION,
            "baseModel": MODEL_ID,
            "vaeModel": VAE_MODEL_ID,
            "datasetFingerprint": self.dataset_fingerprint,
            "triggerToken": self.trigger_token,
            "sampleCount": len(self.samples),
            "weaponClasses": sorted({sample.weapon_class for sample in self.samples}),
            "trainingResolution": [512, 768],
            "maxTrainSteps": self.settings.max_train_steps,
            "checkpointSteps": self.settings.checkpoint_steps,
            "gradientAccumulationSteps": self.settings.gradient_accumulation_steps,
            "learningRate": self.settings.learning_rate,
            "rank": self.settings.rank,
            "seed": self.settings.seed,
            "snrGamma": self.settings.snr_gamma,
            "precision": "fp16",
            "trainTextEncoders": False,
            "featureCaching": True,
        }


def create_training_plan(settings: LoraTrainingSettings) -> LoraTrainingPlan:
    output_root = settings.output_directory.resolve()
    feature_cache_root = settings.feature_cache_directory.resolve()
    dataset_roots = tuple(path.resolve() for path in settings.dataset_directories)
    if output_root == feature_cache_root:
        raise ValueError("Output and feature cache directories must be different.")
    if output_root.exists() and not settings.resume:
        raise ValueError("The training output directory already exists; use --resume explicitly.")
    if settings.resume and not output_root.is_dir():
        raise ValueError("The requested training run cannot be resumed because it does not exist.")

    samples: list[TrainingSample] = []
    known_image_hashes: set[str] = set()
    trigger_tokens: set[str] = set()
    fingerprint = hashlib.sha256()
    for dataset_root in dataset_roots:
        if not dataset_root.is_dir():
            raise ValueError(f"Prepared dataset does not exist: {dataset_root.name}")
        report = _read_json_object(dataset_root / "dataset-report.json")
        if report.get("trainingResolution") != [512, 768]:
            raise ValueError(f"Prepared dataset has an unsupported resolution: {dataset_root.name}")
        weapon_class = report.get("weaponClass")
        if weapon_class not in {"one-handed-sword", "greatsword"}:
            raise ValueError(f"Prepared dataset has an unsupported weapon class: {dataset_root.name}")

        manifest_path = dataset_root / "manifest.jsonl"
        if not manifest_path.is_file():
            raise ValueError(f"Prepared dataset manifest is missing: {dataset_root.name}")
        records = _read_manifest(manifest_path)
        if report.get("acceptedCount") != len(records):
            raise ValueError(f"Prepared dataset report and manifest disagree: {dataset_root.name}")

        fingerprint.update(dataset_root.name.encode("utf-8"))
        for record in records:
            image_path = _safe_file(dataset_root, record.get("image"), ".png")
            caption_path = _safe_file(dataset_root, record.get("caption_file"), ".txt")
            caption = record.get("caption")
            if not isinstance(caption, str) or not caption.strip():
                raise ValueError(f"Prepared dataset contains an invalid caption: {dataset_root.name}")
            trigger_token = caption.split(",", 1)[0].strip()
            if not _TRIGGER_PATTERN.fullmatch(trigger_token):
                raise ValueError(f"Prepared dataset contains an invalid trigger token: {dataset_root.name}")
            trigger_tokens.add(trigger_token)
            if caption_path.read_text(encoding="utf-8").strip() != caption:
                raise ValueError(f"Caption file and manifest disagree: {caption_path.name}")
            image_hash = hashlib.sha256(image_path.read_bytes()).hexdigest()
            if image_hash in known_image_hashes:
                raise ValueError("Prepared datasets contain a duplicate normalized image.")
            known_image_hashes.add(image_hash)
            fingerprint.update(image_hash.encode("ascii"))
            fingerprint.update(caption.encode("utf-8"))
            samples.append(TrainingSample(image_path, caption, weapon_class, image_hash))

    samples.sort(key=lambda sample: (sample.weapon_class, sample.image_path.name))
    if settings.max_samples is not None:
        samples = samples[: settings.max_samples]
    if not samples:
        raise ValueError("The training plan does not contain any samples.")
    if len(trigger_tokens) != 1:
        raise ValueError("All prepared datasets must use the same trigger token.")
    fingerprint.update(str(settings.max_samples).encode("ascii"))
    return LoraTrainingPlan(
        settings,
        tuple(samples),
        fingerprint.hexdigest(),
        next(iter(trigger_tokens)),
    )


def write_training_plan(plan: LoraTrainingPlan, path: Path) -> None:
    path.write_text(json.dumps(plan.public_record(), indent=2) + "\n", encoding="utf-8")


def _read_json_object(path: Path) -> dict[str, object]:
    if not path.is_file():
        raise ValueError(f"Required dataset file is missing: {path.name}")
    try:
        value = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exception:
        raise ValueError(f"Dataset file is invalid: {path.name}") from exception
    if not isinstance(value, dict):
        raise ValueError(f"Dataset file must contain an object: {path.name}")
    return value


def _read_manifest(path: Path) -> list[dict[str, object]]:
    records: list[dict[str, object]] = []
    try:
        for line in path.read_text(encoding="utf-8").splitlines():
            if not line.strip():
                continue
            value = json.loads(line)
            if not isinstance(value, dict):
                raise ValueError("Manifest records must be objects.")
            records.append(value)
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exception:
        raise ValueError(f"Dataset manifest is invalid: {path.parent.name}") from exception
    return records


def _safe_file(root: Path, value: object, expected_suffix: str) -> Path:
    if not isinstance(value, str) or not value or Path(value).name != value:
        raise ValueError("Dataset manifest contains an unsafe file name.")
    path = root / value
    if path.suffix.lower() != expected_suffix or not path.is_file() or path.is_symlink():
        raise ValueError(f"Dataset manifest references an invalid file: {value}")
    return path
