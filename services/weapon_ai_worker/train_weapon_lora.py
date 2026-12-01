from __future__ import annotations

import argparse
from pathlib import Path

from .lora_training import LoraTrainingSettings, create_training_plan
from .sdxl_lora_trainer import train_sdxl_weapon_lora


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Train the local SDXL weapon LoRA with an 8 GB VRAM profile"
    )
    parser.add_argument("datasets", nargs="+", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--feature-cache", type=Path, required=True)
    parser.add_argument("--steps", type=int, default=800)
    parser.add_argument("--checkpoint-steps", type=int, default=100)
    parser.add_argument("--gradient-accumulation", type=int, default=1)
    parser.add_argument("--learning-rate", type=float, default=1e-4)
    parser.add_argument("--rank", type=int, default=8)
    parser.add_argument("--seed", type=int, default=1701)
    parser.add_argument("--snr-gamma", type=float, default=5.0)
    parser.add_argument("--max-samples", type=int)
    parser.add_argument("--resume", action="store_true")
    arguments = parser.parse_args()

    plan = create_training_plan(
        LoraTrainingSettings(
            dataset_directories=tuple(arguments.datasets),
            output_directory=arguments.output,
            feature_cache_directory=arguments.feature_cache,
            max_train_steps=arguments.steps,
            checkpoint_steps=arguments.checkpoint_steps,
            gradient_accumulation_steps=arguments.gradient_accumulation,
            learning_rate=arguments.learning_rate,
            rank=arguments.rank,
            seed=arguments.seed,
            snr_gamma=arguments.snr_gamma,
            max_samples=arguments.max_samples,
            resume=arguments.resume,
        )
    )
    print(
        f"Training {len(plan.samples)} samples for {plan.settings.max_train_steps} steps",
        flush=True,
    )
    weights = train_sdxl_weapon_lora(plan)
    print(f"LoRA weights: {weights}", flush=True)


if __name__ == "__main__":
    main()
