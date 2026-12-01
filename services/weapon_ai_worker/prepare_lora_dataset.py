from __future__ import annotations

import argparse
from pathlib import Path

from .lora_dataset import prepare_lora_dataset


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Validate and normalize weapon images for local LoRA training"
    )
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument(
        "--weapon-class",
        choices=("one-handed-sword", "greatsword"),
        default="one-handed-sword",
    )
    parser.add_argument("--trigger-token", default="scrlweapon")
    arguments = parser.parse_args()

    result = prepare_lora_dataset(
        arguments.source,
        arguments.output,
        weapon_class=arguments.weapon_class,
        trigger_token=arguments.trigger_token,
    )
    print(f"Accepted: {len(result.accepted)}")
    print(f"Rejected: {len(result.rejected)}")
    print(f"Report: {(arguments.output / 'dataset-report.json').resolve()}")
    if not result.accepted:
        raise SystemExit(2)


if __name__ == "__main__":
    main()
