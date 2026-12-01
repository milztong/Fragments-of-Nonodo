from __future__ import annotations

import gc
import hashlib
import io
import threading
from dataclasses import dataclass
from pathlib import Path
from typing import Any

from .background import (
    has_single_large_component,
    has_sufficient_transparency,
    has_upright_weapon_silhouette,
    remove_connected_edge_background,
)
from .contracts import GenerationRequest
from .engine import EngineBusyError, GeneratedImage, InvalidGeneratedImageError
from .lora_artifact import LoraArtifact, load_lora_artifact
from .prompting import NEGATIVE_PROMPT, build_prompt


@dataclass(frozen=True)
class SdxlInferenceSettings:
    """Local preview profile sized for an 8 GB graphics card."""

    inference_steps: int = 12
    guidance_scale: float = 7.0
    generation_width: int = 384
    generation_height: int = 576
    lora_directory: Path | None = None
    lora_scale: float = 1.0
    rejected_output_directory: Path | None = None

    def __post_init__(self) -> None:
        if self.inference_steps < 1:
            raise ValueError("inference_steps must be positive.")
        if self.guidance_scale <= 1:
            raise ValueError("guidance_scale must enable classifier-free guidance.")
        if not 0 < self.lora_scale <= 2:
            raise ValueError("lora_scale must be greater than zero and at most two.")
        if (
            self.generation_width < 256
            or self.generation_height < 256
            or self.generation_width % 8
            or self.generation_height % 8
        ):
            raise ValueError("Generation dimensions must be multiples of eight and at least 256.")


class SdxlWeaponEngine:
    MODEL_ID = "stabilityai/stable-diffusion-xl-base-1.0"
    VAE_MODEL_ID = "madebyollin/sdxl-vae-fp16-fix"
    LOCK_TIMEOUT_SECONDS = 10

    def __init__(
        self,
        settings: SdxlInferenceSettings | None = None,
        *,
        local_files_only: bool = True,
    ) -> None:
        self._settings = settings or SdxlInferenceSettings()
        self._local_files_only = local_files_only
        self._pipeline: Any | None = None
        self._torch: Any | None = None
        self._lora_artifact: LoraArtifact | None = None
        self._lock = threading.Lock()

    @property
    def provider_name(self) -> str:
        return "local-diffusers-lora" if self._settings.lora_directory else "local-diffusers"

    @property
    def model_name(self) -> str:
        if self._settings.lora_directory is None:
            return self.MODEL_ID
        return (
            f"{self.MODEL_ID}+{self._settings.lora_directory.name}"
            f"@{self._settings.lora_scale:.2f}"
        )

    def load(self) -> None:
        with self._lock:
            if self._pipeline is not None:
                return
            try:
                import torch
                from diffusers import AutoencoderKL, StableDiffusionXLPipeline
            except ImportError as exception:
                raise RuntimeError(
                    "SDXL dependencies are missing. Run scripts/setup-ai-worker.ps1 first."
                ) from exception
            if not torch.cuda.is_available():
                raise RuntimeError("SDXL requires a CUDA-enabled PyTorch installation.")

            vae = AutoencoderKL.from_pretrained(
                self.VAE_MODEL_ID,
                torch_dtype=torch.float16,
                use_safetensors=True,
                local_files_only=self._local_files_only,
                low_cpu_mem_usage=True,
            )
            pipeline = StableDiffusionXLPipeline.from_pretrained(
                self.MODEL_ID,
                dtype=torch.float16,
                use_safetensors=True,
                variant="fp16",
                vae=vae,
                local_files_only=self._local_files_only,
                low_cpu_mem_usage=True,
            )
            if self._settings.lora_directory is not None:
                artifact = load_lora_artifact(self._settings.lora_directory)
                pipeline.load_lora_weights(
                    str(artifact.directory),
                    weight_name=artifact.weights_path.name,
                    adapter_name="weapon",
                    local_files_only=True,
                )
                pipeline.set_adapters("weapon", adapter_weights=self._settings.lora_scale)
                self._lora_artifact = artifact
            pipeline.enable_model_cpu_offload()
            pipeline.vae.enable_slicing()
            pipeline.vae.enable_tiling()
            pipeline.set_progress_bar_config(disable=False)
            self._torch = torch
            self._pipeline = pipeline

    def generate(self, request: GenerationRequest) -> GeneratedImage:
        self.load()
        if not self._lock.acquire(timeout=self.LOCK_TIMEOUT_SECONDS):
            raise EngineBusyError("The local image engine is already generating another weapon.")
        try:
            assert self._pipeline is not None
            assert self._torch is not None
            seed = _resolve_seed(request)
            generator = self._torch.Generator(device="cpu").manual_seed(seed)
            prompt = build_prompt(request)
            if self._lora_artifact is not None:
                prompt = f"{self._lora_artifact.trigger_token}, {prompt}"
            try:
                result = self._pipeline(
                    prompt=prompt,
                    negative_prompt=NEGATIVE_PROMPT,
                    width=self._settings.generation_width,
                    height=self._settings.generation_height,
                    num_inference_steps=self._settings.inference_steps,
                    guidance_scale=self._settings.guidance_scale,
                    generator=generator,
                    num_images_per_prompt=1,
                )
                raw = result.images[0]
                isolated = remove_connected_edge_background(raw)
                try:
                    _validate_candidate(isolated)
                except InvalidGeneratedImageError:
                    if self._settings.rejected_output_directory is not None:
                        _save_rejected_candidate(
                            raw,
                            isolated,
                            self._settings.rejected_output_directory,
                            request.request_id,
                            seed,
                        )
                    raise
                image = _place_inside_requested_bounds(isolated, request)
                buffer = io.BytesIO()
                image.save(buffer, format="PNG", optimize=True)
                return GeneratedImage(
                    png_bytes=buffer.getvalue(),
                    provider=self.provider_name,
                    model=self.model_name,
                    provider_request_id=f"{request.request_id}:{seed}",
                    prompt=prompt,
                    variation_seed=seed,
                )
            finally:
                self._pipeline.maybe_free_model_hooks()
                self._torch.cuda.empty_cache()
                gc.collect()
        finally:
            self._lock.release()


def _resolve_seed(request: GenerationRequest) -> int:
    if request.variation_seed is not None:
        return request.variation_seed
    digest = hashlib.sha256(request.request_id.encode("utf-8")).digest()
    return int.from_bytes(digest[:4], "big")


def _validate_candidate(image: Any) -> None:
    if not has_sufficient_transparency(image):
        raise InvalidGeneratedImageError(
            "Generated image did not contain a removable plain background."
        )
    if not has_single_large_component(image):
        raise InvalidGeneratedImageError(
            "Generated image did not contain exactly one main weapon."
        )
    if not has_upright_weapon_silhouette(image):
        raise InvalidGeneratedImageError(
            "Generated image did not contain one upright weapon silhouette."
        )


def _save_rejected_candidate(
    raw: Any,
    isolated: Any,
    output_directory: Path,
    request_id: str,
    seed: int,
) -> None:
    """Persist opt-in diagnostics without placing request data in file names."""
    output_directory.mkdir(parents=True, exist_ok=True)
    identity = hashlib.sha256(request_id.encode("utf-8")).hexdigest()[:12]
    prefix = f"rejected-{seed}-{identity}"
    raw.save(output_directory / f"{prefix}-raw.png", format="PNG", optimize=True)
    isolated.save(output_directory / f"{prefix}-isolated.png", format="PNG", optimize=True)


def _place_inside_requested_bounds(image: Any, request: GenerationRequest) -> Any:
    from PIL import Image

    alpha_bounds = image.getchannel("A").getbbox()
    if alpha_bounds is None:
        raise InvalidGeneratedImageError("Generated image became fully transparent.")
    cropped = image.crop(alpha_bounds)
    canvas_width = request.canvas.width
    canvas_height = request.canvas.height
    target_width = max(1, round(canvas_width * request.allowed_bounds.width))
    target_height = max(1, round(canvas_height * request.allowed_bounds.height))
    scale = min(target_width / cropped.width, target_height / cropped.height)
    fitted = cropped.resize(
        (max(1, round(cropped.width * scale)), max(1, round(cropped.height * scale))),
        Image.Resampling.LANCZOS,
    )
    left = round(canvas_width * request.allowed_bounds.x + (target_width - fitted.width) / 2)
    allowed_bottom = canvas_height - round(canvas_height * request.allowed_bounds.y)
    top = allowed_bottom - fitted.height
    canvas = Image.new("RGBA", (canvas_width, canvas_height), (0, 0, 0, 0))
    canvas.alpha_composite(fitted, (left, top))
    return canvas
