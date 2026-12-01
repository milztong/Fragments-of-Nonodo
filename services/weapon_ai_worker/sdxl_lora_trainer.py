from __future__ import annotations

import gc
import hashlib
import json
import random
import shutil
import time
import uuid
from pathlib import Path
from typing import Any

from .lora_training import (
    MODEL_ID,
    VAE_MODEL_ID,
    LoraTrainingPlan,
    write_training_plan,
)


def train_sdxl_weapon_lora(plan: LoraTrainingPlan) -> Path:
    dependencies = _training_dependencies()
    torch = dependencies["torch"]
    if not torch.cuda.is_available():
        raise RuntimeError("SDXL LoRA training requires a CUDA-enabled PyTorch installation.")

    output_root = plan.settings.output_directory.resolve()
    if plan.settings.resume:
        _validate_resume_plan(plan, output_root)

    feature_root = _prepare_feature_cache(plan, dependencies)
    if not plan.settings.resume:
        output_root.mkdir(parents=True)
        write_training_plan(plan, output_root / "training-plan.json")
    started = time.monotonic()
    torch.manual_seed(plan.settings.seed)
    torch.cuda.manual_seed_all(plan.settings.seed)

    DDPMScheduler = dependencies["DDPMScheduler"]
    UNet2DConditionModel = dependencies["UNet2DConditionModel"]
    LoraConfig = dependencies["LoraConfig"]
    noise_scheduler = DDPMScheduler.from_pretrained(
        MODEL_ID,
        subfolder="scheduler",
        local_files_only=True,
    )
    unet = UNet2DConditionModel.from_pretrained(
        MODEL_ID,
        subfolder="unet",
        variant="fp16",
        dtype=torch.float16,
        use_safetensors=True,
        local_files_only=True,
        low_cpu_mem_usage=True,
    )
    unet.requires_grad_(False)
    unet.add_adapter(
        LoraConfig(
            r=plan.settings.rank,
            lora_alpha=plan.settings.rank,
            init_lora_weights="gaussian",
            target_modules=["to_k", "to_q", "to_v", "to_out.0"],
        )
    )
    for parameter in unet.parameters():
        if parameter.requires_grad:
            parameter.data = parameter.data.float()
    unet.enable_gradient_checkpointing()
    unet.to(device="cuda", memory_format=torch.channels_last)
    unet.train()

    trainable = [parameter for parameter in unet.parameters() if parameter.requires_grad]
    optimizer = torch.optim.AdamW(
        trainable,
        lr=plan.settings.learning_rate,
        betas=(0.9, 0.999),
        weight_decay=0.01,
        eps=1e-8,
    )
    scaler = torch.amp.GradScaler("cuda")
    noise_generator = torch.Generator(device="cuda").manual_seed(plan.settings.seed)
    state = _resume_if_requested(
        plan,
        output_root,
        unet,
        optimizer,
        scaler,
        noise_generator,
        dependencies,
    )
    optimizer_step = state["optimizer_step"]
    epoch = state["epoch"]
    position = state["position"]
    running_loss = 0.0
    completed_micro_steps = 0
    optimizer.zero_grad(set_to_none=True)

    feature_files = sorted(feature_root.glob("*.safetensors"))
    if len(feature_files) != len(plan.samples):
        raise RuntimeError("The feature cache is incomplete.")

    while optimizer_step < plan.settings.max_train_steps:
        order = list(range(len(feature_files)))
        random.Random(plan.settings.seed + epoch).shuffle(order)
        while position < len(order) and optimizer_step < plan.settings.max_train_steps:
            feature = dependencies["load_file"](
                str(feature_files[order[position]]),
                device="cpu",
            )
            position += 1
            latents = feature["latents"].unsqueeze(0).to("cuda", dtype=torch.float16)
            prompt_embeds = feature["prompt_embeds"].unsqueeze(0).to(
                "cuda", dtype=torch.float16
            )
            pooled = feature["pooled_prompt_embeds"].unsqueeze(0).to(
                "cuda", dtype=torch.float16
            )
            time_ids = feature["time_ids"].unsqueeze(0).to("cuda", dtype=torch.float16)
            noise = torch.randn(
                latents.shape,
                generator=noise_generator,
                device="cuda",
                dtype=latents.dtype,
            )
            timesteps = torch.randint(
                0,
                noise_scheduler.config.num_train_timesteps,
                (latents.shape[0],),
                generator=noise_generator,
                device="cuda",
                dtype=torch.long,
            )
            noisy_latents = noise_scheduler.add_noise(latents, noise, timesteps)
            with torch.autocast(device_type="cuda", dtype=torch.float16):
                prediction = unet(
                    noisy_latents,
                    timesteps,
                    prompt_embeds,
                    added_cond_kwargs={"text_embeds": pooled, "time_ids": time_ids},
                    return_dict=False,
                )[0]
                target = _training_target(noise_scheduler, latents, noise, timesteps)
                loss = _min_snr_loss(
                    prediction,
                    target,
                    timesteps,
                    noise_scheduler,
                    plan.settings.snr_gamma,
                )
                scaled_loss = loss / plan.settings.gradient_accumulation_steps
            scaler.scale(scaled_loss).backward()
            running_loss += float(loss.detach().cpu())
            completed_micro_steps += 1

            if completed_micro_steps % plan.settings.gradient_accumulation_steps != 0:
                continue
            scaler.unscale_(optimizer)
            torch.nn.utils.clip_grad_norm_(trainable, 1.0)
            scaler.step(optimizer)
            scaler.update()
            optimizer.zero_grad(set_to_none=True)
            optimizer_step += 1

            if optimizer_step == 1 or optimizer_step % 10 == 0:
                average_loss = running_loss / completed_micro_steps
                memory_gb = torch.cuda.max_memory_allocated() / (1024**3)
                print(
                    f"step {optimizer_step}/{plan.settings.max_train_steps} "
                    f"loss={average_loss:.5f} peak_vram={memory_gb:.2f}GB",
                    flush=True,
                )
                running_loss = 0.0
                completed_micro_steps = 0

            if (
                optimizer_step % plan.settings.checkpoint_steps == 0
                or optimizer_step == plan.settings.max_train_steps
            ):
                _save_checkpoint(
                    output_root,
                    optimizer_step,
                    epoch,
                    position,
                    unet,
                    optimizer,
                    scaler,
                    noise_generator,
                    dependencies,
                )
        if position >= len(order):
            epoch += 1
            position = 0

    weights_path = _save_final_weights(output_root, unet, dependencies)
    weights_bytes = weights_path.stat().st_size
    weights_sha256 = hashlib.sha256(weights_path.read_bytes()).hexdigest()
    report = plan.public_record() | {
        "completedSteps": optimizer_step,
        "elapsedSeconds": round(time.monotonic() - started, 3),
        "gpu": torch.cuda.get_device_name(0),
        "peakVramGb": round(torch.cuda.max_memory_allocated() / (1024**3), 3),
        "weights": weights_path.name,
        "weightsBytes": weights_bytes,
        "weightsSha256": weights_sha256,
    }
    (output_root / "training-report.json").write_text(
        json.dumps(report, indent=2) + "\n",
        encoding="utf-8",
    )
    return weights_path


def _prepare_feature_cache(plan: LoraTrainingPlan, dependencies: dict[str, Any]) -> Path:
    torch = dependencies["torch"]
    cache_root = plan.settings.feature_cache_directory.resolve() / plan.dataset_fingerprint
    manifest_path = cache_root / "cache-manifest.json"
    if manifest_path.is_file():
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        expected = [f"{index:04d}.safetensors" for index in range(len(plan.samples))]
        if (
            manifest.get("datasetFingerprint") == plan.dataset_fingerprint
            and manifest.get("featureFiles") == expected
            and all((cache_root / name).is_file() for name in expected)
        ):
            print(f"Reusing feature cache: {cache_root}", flush=True)
            return cache_root

    if cache_root.exists():
        raise RuntimeError("An incomplete feature cache exists; remove that cache directory explicitly.")
    staging = cache_root.parent / f".{cache_root.name}-{uuid.uuid4().hex}.pending"
    staging.mkdir(parents=True)
    try:
        print("Caching text features (encoder 1/2)...", flush=True)
        first_embeddings = _encode_with_text_encoder(
            [sample.caption for sample in plan.samples],
            encoder_subfolder="text_encoder",
            tokenizer_subfolder="tokenizer",
            encoder_class=dependencies["CLIPTextModel"],
            dependencies=dependencies,
        )
        print("Caching text features (encoder 2/2)...", flush=True)
        second_embeddings, pooled_embeddings = _encode_with_projection_encoder(
            [sample.caption for sample in plan.samples],
            dependencies,
        )
        prompt_embeddings = [
            torch.cat((first, second), dim=-1).contiguous()
            for first, second in zip(first_embeddings, second_embeddings, strict=True)
        ]
        del first_embeddings, second_embeddings
        gc.collect()
        torch.cuda.empty_cache()

        AutoencoderKL = dependencies["AutoencoderKL"]
        vae = AutoencoderKL.from_pretrained(
            VAE_MODEL_ID,
            dtype=torch.float16,
            use_safetensors=True,
            local_files_only=True,
            low_cpu_mem_usage=True,
        ).to("cuda")
        vae.eval()
        vae.enable_slicing()
        vae.enable_tiling()
        feature_files: list[str] = []
        for index, sample in enumerate(plan.samples):
            pixels = _load_pixels(sample.image_path, torch).to("cuda", dtype=torch.float16)
            with torch.inference_mode(), torch.autocast("cuda", dtype=torch.float16):
                latent = vae.encode(pixels).latent_dist.mode()
                latent = latent * vae.config.scaling_factor
            name = f"{index:04d}.safetensors"
            dependencies["save_file"](
                {
                    "latents": latent[0].detach().cpu().contiguous(),
                    "prompt_embeds": prompt_embeddings[index].contiguous(),
                    "pooled_prompt_embeds": pooled_embeddings[index].contiguous(),
                    "time_ids": torch.tensor(
                        [768, 512, 0, 0, 768, 512],
                        dtype=torch.float16,
                    ),
                },
                str(staging / name),
            )
            feature_files.append(name)
            if (index + 1) % 12 == 0 or index + 1 == len(plan.samples):
                print(f"Cached {index + 1}/{len(plan.samples)} images", flush=True)
        del vae, prompt_embeddings, pooled_embeddings
        gc.collect()
        torch.cuda.empty_cache()

        (staging / "cache-manifest.json").write_text(
            json.dumps(
                {
                    "formatVersion": 1,
                    "datasetFingerprint": plan.dataset_fingerprint,
                    "featureFiles": feature_files,
                    "baseModel": MODEL_ID,
                    "vaeModel": VAE_MODEL_ID,
                },
                indent=2,
            )
            + "\n",
            encoding="utf-8",
        )
        cache_root.parent.mkdir(parents=True, exist_ok=True)
        staging.rename(cache_root)
    except Exception:
        shutil.rmtree(staging, ignore_errors=True)
        raise
    return cache_root


def _encode_with_text_encoder(
    captions: list[str],
    *,
    encoder_subfolder: str,
    tokenizer_subfolder: str,
    encoder_class: Any,
    dependencies: dict[str, Any],
) -> list[Any]:
    torch = dependencies["torch"]
    tokenizer = dependencies["CLIPTokenizer"].from_pretrained(
        MODEL_ID,
        subfolder=tokenizer_subfolder,
        local_files_only=True,
    )
    encoder = encoder_class.from_pretrained(
        MODEL_ID,
        subfolder=encoder_subfolder,
        variant="fp16",
        dtype=torch.float16,
        use_safetensors=True,
        local_files_only=True,
        low_cpu_mem_usage=True,
    ).to("cuda")
    encoder.eval()
    embeddings: list[Any] = []
    with torch.inference_mode():
        for caption in captions:
            tokens = tokenizer(
                caption,
                padding="max_length",
                max_length=tokenizer.model_max_length,
                truncation=True,
                return_tensors="pt",
            ).input_ids.to("cuda")
            output = encoder(tokens, output_hidden_states=True)
            embeddings.append(output.hidden_states[-2][0].detach().cpu().contiguous())
    del encoder, tokenizer
    gc.collect()
    torch.cuda.empty_cache()
    return embeddings


def _encode_with_projection_encoder(
    captions: list[str], dependencies: dict[str, Any]
) -> tuple[list[Any], list[Any]]:
    torch = dependencies["torch"]
    tokenizer = dependencies["CLIPTokenizer"].from_pretrained(
        MODEL_ID,
        subfolder="tokenizer_2",
        local_files_only=True,
    )
    encoder = dependencies["CLIPTextModelWithProjection"].from_pretrained(
        MODEL_ID,
        subfolder="text_encoder_2",
        variant="fp16",
        dtype=torch.float16,
        use_safetensors=True,
        local_files_only=True,
        low_cpu_mem_usage=True,
    ).to("cuda")
    encoder.eval()
    embeddings: list[Any] = []
    pooled: list[Any] = []
    with torch.inference_mode():
        for caption in captions:
            tokens = tokenizer(
                caption,
                padding="max_length",
                max_length=tokenizer.model_max_length,
                truncation=True,
                return_tensors="pt",
            ).input_ids.to("cuda")
            output = encoder(tokens, output_hidden_states=True)
            embeddings.append(output.hidden_states[-2][0].detach().cpu().contiguous())
            pooled.append(output[0][0].detach().cpu().contiguous())
    del encoder, tokenizer
    gc.collect()
    torch.cuda.empty_cache()
    return embeddings, pooled


def _load_pixels(image_path: Path, torch: Any) -> Any:
    import numpy
    from PIL import Image

    with Image.open(image_path) as image:
        rgb = image.convert("RGB")
        if rgb.size != (512, 768):
            raise ValueError(f"Training image has an unexpected size: {image_path.name}")
        array = numpy.asarray(rgb, dtype=numpy.float32).copy()
    tensor = torch.from_numpy(array).permute(2, 0, 1).unsqueeze(0)
    return tensor / 127.5 - 1.0


def _training_target(noise_scheduler: Any, latents: Any, noise: Any, timesteps: Any) -> Any:
    prediction_type = noise_scheduler.config.prediction_type
    if prediction_type == "epsilon":
        return noise
    if prediction_type == "v_prediction":
        return noise_scheduler.get_velocity(latents, noise, timesteps)
    raise ValueError(f"Unsupported scheduler prediction type: {prediction_type}")


def _min_snr_loss(
    prediction: Any,
    target: Any,
    timesteps: Any,
    noise_scheduler: Any,
    gamma: float,
) -> Any:
    import torch
    import torch.nn.functional as functional

    mse = functional.mse_loss(prediction.float(), target.float(), reduction="none")
    mse = mse.mean(dim=tuple(range(1, mse.ndim)))
    alphas = noise_scheduler.alphas_cumprod.to(timesteps.device)[timesteps].float()
    snr = alphas / (1 - alphas).clamp_min(1e-8)
    weights = torch.minimum(snr, torch.full_like(snr, gamma))
    if noise_scheduler.config.prediction_type == "v_prediction":
        weights = weights / (snr + 1)
    else:
        weights = weights / snr.clamp_min(1e-8)
    return (mse * weights).mean()


def _save_checkpoint(
    output_root: Path,
    optimizer_step: int,
    epoch: int,
    position: int,
    unet: Any,
    optimizer: Any,
    scaler: Any,
    noise_generator: Any,
    dependencies: dict[str, Any],
) -> None:
    checkpoint = output_root / f"checkpoint-{optimizer_step:06d}"
    staging = output_root / f".checkpoint-{optimizer_step:06d}-{uuid.uuid4().hex}.pending"
    staging.mkdir()
    try:
        raw_state = dependencies["get_peft_model_state_dict"](unet)
        dependencies["save_file"](
            {key: value.detach().cpu().contiguous() for key, value in raw_state.items()},
            str(staging / "adapter_model.safetensors"),
        )
        dependencies["torch"].save(
            {
                "optimizer": optimizer.state_dict(),
                "scaler": scaler.state_dict(),
                "optimizer_step": optimizer_step,
                "epoch": epoch,
                "position": position,
                "noise_generator_state": noise_generator.get_state().cpu(),
            },
            staging / "training-state.pt",
        )
        staging.rename(checkpoint)
    except Exception:
        shutil.rmtree(staging, ignore_errors=True)
        raise
    print(f"Saved checkpoint {optimizer_step}", flush=True)


def _resume_if_requested(
    plan: LoraTrainingPlan,
    output_root: Path,
    unet: Any,
    optimizer: Any,
    scaler: Any,
    noise_generator: Any,
    dependencies: dict[str, Any],
) -> dict[str, int]:
    initial = {"optimizer_step": 0, "epoch": 0, "position": 0}
    if not plan.settings.resume:
        return initial
    checkpoints = sorted(
        (path for path in output_root.glob("checkpoint-*") if path.is_dir()),
        key=lambda path: path.name,
    )
    if not checkpoints:
        print("No checkpoint exists yet; restarting the recorded run from step 0", flush=True)
        return initial
    latest = checkpoints[-1]
    adapter_state = dependencies["load_file"](
        str(latest / "adapter_model.safetensors"), device="cpu"
    )
    dependencies["set_peft_model_state_dict"](unet, adapter_state)
    state = dependencies["torch"].load(
        latest / "training-state.pt",
        map_location="cpu",
        weights_only=True,
    )
    optimizer.load_state_dict(state["optimizer"])
    scaler.load_state_dict(state["scaler"])
    noise_generator.set_state(state["noise_generator_state"])
    print(f"Resuming from {latest.name}", flush=True)
    return {
        "optimizer_step": int(state["optimizer_step"]),
        "epoch": int(state["epoch"]),
        "position": int(state["position"]),
    }


def _save_final_weights(output_root: Path, unet: Any, dependencies: dict[str, Any]) -> Path:
    raw_state = dependencies["get_peft_model_state_dict"](unet)
    diffusers_state = dependencies["convert_state_dict_to_diffusers"](raw_state)
    dependencies["StableDiffusionXLPipeline"].save_lora_weights(
        output_root,
        unet_lora_layers=diffusers_state,
        safe_serialization=True,
    )
    return output_root / "pytorch_lora_weights.safetensors"


def _validate_resume_plan(plan: LoraTrainingPlan, output_root: Path) -> None:
    recorded_path = output_root / "training-plan.json"
    if not recorded_path.is_file():
        raise ValueError("The training output has no plan and cannot be resumed safely.")
    recorded = json.loads(recorded_path.read_text(encoding="utf-8"))
    if recorded != plan.public_record():
        raise ValueError("The requested settings do not match the original training plan.")


def _training_dependencies() -> dict[str, Any]:
    try:
        import torch
        from diffusers import (
            AutoencoderKL,
            DDPMScheduler,
            StableDiffusionXLPipeline,
            UNet2DConditionModel,
        )
        from diffusers.utils import convert_state_dict_to_diffusers
        from peft import LoraConfig, set_peft_model_state_dict
        from peft.utils import get_peft_model_state_dict
        from safetensors.torch import load_file, save_file
        from transformers import CLIPTextModel, CLIPTextModelWithProjection, CLIPTokenizer
    except ImportError as exception:
        raise RuntimeError(
            "LoRA dependencies are missing. Run scripts/setup-ai-worker.ps1 first."
        ) from exception
    return locals()
