from __future__ import annotations

from pathlib import Path

from .engine import PlaceholderWeaponEngine, RetryingWeaponImageEngine, WeaponImageEngine


def create_engine(
    name: str,
    *,
    lora_directory: Path | None = None,
    lora_scale: float = 1.0,
    rejected_output_directory: Path | None = None,
    candidate_attempts: int = 1,
) -> WeaponImageEngine:
    normalized = name.strip().lower()
    if normalized == "placeholder":
        if lora_directory is not None:
            raise ValueError("LoRA weights require the SDXL engine.")
        if rejected_output_directory is not None:
            raise ValueError("Rejected-image diagnostics require the SDXL engine.")
        engine: WeaponImageEngine = PlaceholderWeaponEngine()
        return _with_candidate_attempts(engine, candidate_attempts)
    if normalized == "sdxl":
        from .sdxl_engine import SdxlInferenceSettings, SdxlWeaponEngine

        engine = SdxlWeaponEngine(
            SdxlInferenceSettings(
                lora_directory=lora_directory,
                lora_scale=lora_scale,
                rejected_output_directory=rejected_output_directory,
            )
        )
        return _with_candidate_attempts(engine, candidate_attempts)
    raise ValueError(f"Unsupported engine: {name}")


def _with_candidate_attempts(
    engine: WeaponImageEngine,
    candidate_attempts: int,
) -> WeaponImageEngine:
    if candidate_attempts == 1:
        return engine
    return RetryingWeaponImageEngine(engine, candidate_attempts)
