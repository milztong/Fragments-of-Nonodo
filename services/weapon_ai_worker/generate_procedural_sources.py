from __future__ import annotations

import argparse
from pathlib import Path

from .procedural_sources import (
    SUPPORTED_WEAPON_CLASSES,
    generate_procedural_weapon_sources,
)


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Generate original deterministic sword sources for LoRA training"
    )
    parser.add_argument("output_root", type=Path)
    parser.add_argument("--count", type=int, default=48)
    parser.add_argument("--seed", type=int, default=1701)
    parser.add_argument(
        "--weapon-class",
        action="append",
        choices=SUPPORTED_WEAPON_CLASSES,
        dest="weapon_classes",
    )
    arguments = parser.parse_args()
    weapon_classes = arguments.weapon_classes or list(SUPPORTED_WEAPON_CLASSES)

    for offset, weapon_class in enumerate(weapon_classes):
        output = arguments.output_root / weapon_class
        generated = generate_procedural_weapon_sources(
            output,
            weapon_class=weapon_class,
            count=arguments.count,
            seed=arguments.seed + offset,
        )
        print(f"{weapon_class}: {len(generated)} sources -> {output.resolve()}")


if __name__ == "__main__":
    main()
