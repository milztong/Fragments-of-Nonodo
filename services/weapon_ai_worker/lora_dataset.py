from __future__ import annotations

import hashlib
import json
import re
import shutil
import uuid
from dataclasses import asdict, dataclass
from pathlib import Path

from PIL import Image

from .background import (
    has_single_large_component,
    has_sufficient_transparency,
    has_upright_weapon_silhouette,
    remove_connected_edge_background,
)


DATASET_FORMAT_VERSION = 1
TRAINING_WIDTH = 512
TRAINING_HEIGHT = 768
MINIMUM_VISIBLE_WIDTH = 8
MINIMUM_VISIBLE_HEIGHT = 96
SUPPORTED_EXTENSIONS = {".jpg", ".jpeg", ".png", ".webp"}
_TRIGGER_PATTERN = re.compile(r"^[a-z][a-z0-9_]{2,31}$")


@dataclass(frozen=True)
class PreparedWeaponImage:
    source: str
    image: str
    caption_file: str
    caption: str
    content_sha256: str


@dataclass(frozen=True)
class RejectedWeaponImage:
    source: str
    reason: str


@dataclass(frozen=True)
class DatasetPreparationResult:
    accepted: tuple[PreparedWeaponImage, ...]
    rejected: tuple[RejectedWeaponImage, ...]


def prepare_lora_dataset(
    source_directory: Path,
    output_directory: Path,
    *,
    weapon_class: str,
    trigger_token: str,
) -> DatasetPreparationResult:
    source_root = source_directory.resolve()
    output_root = output_directory.resolve()
    if not source_root.is_dir():
        raise ValueError("The dataset source directory does not exist.")
    if output_root.exists():
        raise ValueError("The dataset output directory must not already exist.")
    if output_root == source_root or source_root in output_root.parents:
        raise ValueError("The dataset output directory must be outside the source directory.")
    if weapon_class not in {"one-handed-sword", "greatsword"}:
        raise ValueError("The first LoRA dataset supports sword classes only.")
    if not _TRIGGER_PATTERN.fullmatch(trigger_token):
        raise ValueError("The trigger token must be a short lowercase identifier.")

    staging_root = output_root.parent / (
        f".{output_root.name}-{uuid.uuid4().hex}.pending"
    )
    staging_root.mkdir(parents=True)
    accepted: list[PreparedWeaponImage] = []
    rejected: list[RejectedWeaponImage] = []
    known_hashes: set[str] = set()

    try:
        candidates = [
            path
            for path in source_root.rglob("*")
            if path.is_file()
            and not path.is_symlink()
            and path.suffix.lower() in SUPPORTED_EXTENSIONS
        ]
        candidates.sort(
            key=lambda path: (
                not _has_safe_sidecar(path),
                path.relative_to(source_root).as_posix().lower(),
            )
        )
        for source in candidates:
            relative_source = source.relative_to(source_root).as_posix()
            try:
                with Image.open(source) as opened:
                    isolated = _isolate_and_validate(opened)
                caption = _build_caption(
                    source.with_suffix(".txt"),
                    weapon_class,
                    trigger_token,
                )
            except (OSError, UnicodeDecodeError, ValueError) as exception:
                rejected.append(RejectedWeaponImage(relative_source, str(exception)))
                continue

            content_hash = _content_hash(isolated)
            if content_hash in known_hashes:
                rejected.append(RejectedWeaponImage(relative_source, "duplicate image"))
                continue
            known_hashes.add(content_hash)

            sequence = len(accepted) + 1
            stem = f"{sequence:04d}_{_slug(source.stem)}_{content_hash[:8]}"
            image_name = stem + ".png"
            caption_name = stem + ".txt"
            normalized = _normalize_for_training(isolated)
            normalized.save(staging_root / image_name, format="PNG", optimize=True)
            (staging_root / caption_name).write_text(caption + "\n", encoding="utf-8")
            accepted.append(
                PreparedWeaponImage(
                    source=relative_source,
                    image=image_name,
                    caption_file=caption_name,
                    caption=caption,
                    content_sha256=content_hash,
                )
            )

        _write_reports(
            staging_root,
            source_root,
            weapon_class,
            trigger_token,
            accepted,
            rejected,
        )
        staging_root.rename(output_root)
    except Exception:
        shutil.rmtree(staging_root, ignore_errors=True)
        raise

    return DatasetPreparationResult(tuple(accepted), tuple(rejected))


def _isolate_and_validate(source: Image.Image) -> Image.Image:
    if source.width < 32 or source.height < 32:
        raise ValueError("image is smaller than 32 pixels")
    if source.width > 4096 or source.height > 4096:
        raise ValueError("image exceeds the 4096 pixel preparation limit")

    image = source.convert("RGBA")
    if not has_sufficient_transparency(image):
        image = remove_connected_edge_background(image)
    if not has_sufficient_transparency(image):
        raise ValueError("background could not be made sufficiently transparent")
    if not has_single_large_component(image):
        raise ValueError("image does not contain exactly one main weapon")
    if not has_upright_weapon_silhouette(image):
        raise ValueError("weapon silhouette is not narrow and upright")
    bounds = image.getchannel("A").getbbox()
    if bounds is None:
        raise ValueError("weapon is fully transparent")
    visible_width = bounds[2] - bounds[0]
    visible_height = bounds[3] - bounds[1]
    if visible_width < MINIMUM_VISIBLE_WIDTH or visible_height < MINIMUM_VISIBLE_HEIGHT:
        raise ValueError("visible weapon resolution is too low for training")
    return image


def _normalize_for_training(source: Image.Image) -> Image.Image:
    bounds = source.getchannel("A").getbbox()
    if bounds is None:
        raise ValueError("weapon is fully transparent")
    cropped = source.crop(bounds)
    maximum_width = round(TRAINING_WIDTH * 0.82)
    maximum_height = round(TRAINING_HEIGHT * 0.9)
    scale = min(maximum_width / cropped.width, maximum_height / cropped.height)
    fitted = cropped.resize(
        (max(1, round(cropped.width * scale)), max(1, round(cropped.height * scale))),
        Image.Resampling.LANCZOS,
    )
    transparent = Image.new("RGBA", (TRAINING_WIDTH, TRAINING_HEIGHT), (0, 0, 0, 0))
    left = (TRAINING_WIDTH - fitted.width) // 2
    top = (TRAINING_HEIGHT - fitted.height) // 2
    transparent.alpha_composite(fitted, (left, top))
    white = Image.new("RGB", transparent.size, (255, 255, 255))
    white.paste(transparent, mask=transparent.getchannel("A"))
    return white


def _build_caption(sidecar: Path, weapon_class: str, trigger_token: str) -> str:
    class_caption = (
        "one-handed medieval sword"
        if weapon_class == "one-handed-sword"
        else "two-handed medieval greatsword"
    )
    details = ""
    if sidecar.is_file() and not sidecar.is_symlink():
        details = " ".join(sidecar.read_text(encoding="utf-8").split())
        if len(details) > 240 or any(
            ord(character) < 32 or ord(character) == 127 for character in details
        ):
            raise ValueError("caption sidecar is invalid")
    pieces = [
        trigger_token,
        "one single weapon",
        class_caption,
        "complete blade and grip",
        "centered upright front view",
    ]
    if details:
        pieces.append(details)
    pieces.append("isolated on plain white background")
    return ", ".join(pieces)


def _has_safe_sidecar(image_path: Path) -> bool:
    sidecar = image_path.with_suffix(".txt")
    return sidecar.is_file() and not sidecar.is_symlink()


def _content_hash(image: Image.Image) -> str:
    digest = hashlib.sha256()
    digest.update(f"{image.mode}:{image.width}x{image.height}:".encode("ascii"))
    digest.update(image.tobytes())
    return digest.hexdigest()


def _slug(value: str) -> str:
    result = re.sub(r"[^a-z0-9]+", "-", value.lower()).strip("-")
    return (result or "weapon")[:48]


def _write_reports(
    root: Path,
    source_root: Path,
    weapon_class: str,
    trigger_token: str,
    accepted: list[PreparedWeaponImage],
    rejected: list[RejectedWeaponImage],
) -> None:
    with (root / "manifest.jsonl").open("w", encoding="utf-8") as manifest:
        for record in accepted:
            manifest.write(json.dumps(asdict(record), sort_keys=True) + "\n")

    report = {
        "formatVersion": DATASET_FORMAT_VERSION,
        "sourceDirectory": source_root.name,
        "weaponClass": weapon_class,
        "triggerToken": trigger_token,
        "trainingResolution": [TRAINING_WIDTH, TRAINING_HEIGHT],
        "acceptedCount": len(accepted),
        "rejectedCount": len(rejected),
        "accepted": [asdict(record) for record in accepted],
        "rejected": [asdict(record) for record in rejected],
    }
    (root / "dataset-report.json").write_text(
        json.dumps(report, indent=2) + "\n",
        encoding="utf-8",
    )
