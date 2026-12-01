from __future__ import annotations

from .sdxl_engine import SdxlWeaponEngine


def main() -> None:
    engine = SdxlWeaponEngine(local_files_only=False)
    engine.load()
    print(f"Models ready: {engine.model_name} + {engine.VAE_MODEL_ID}")


if __name__ == "__main__":
    main()
