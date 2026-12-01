from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

try:
    from PIL import Image

    from services.weapon_ai_worker.background import (
        has_single_large_component,
        has_sufficient_transparency,
        has_upright_weapon_silhouette,
    )
    from services.weapon_ai_worker.lora_dataset import prepare_lora_dataset
    from services.weapon_ai_worker.procedural_sources import (
        CANVAS_HEIGHT,
        CANVAS_WIDTH,
        GENERATOR_VERSION,
        generate_procedural_weapon_sources,
    )
except ImportError:  # pragma: no cover - dependency-free test run
    Image = None


@unittest.skipIf(Image is None, "Pillow is optional outside the AI worker environment")
class ProceduralSourceTests(unittest.TestCase):
    def test_generation_is_reproducible_and_records_provenance(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            first_root = root / "first"
            second_root = root / "second"

            first = generate_procedural_weapon_sources(
                first_root,
                weapon_class="one-handed-sword",
                count=8,
                seed=82,
            )
            second = generate_procedural_weapon_sources(
                second_root,
                weapon_class="one-handed-sword",
                count=8,
                seed=82,
            )

            self.assertEqual(first, second)
            self.assertEqual(8, len({item.sha256 for item in first}))
            manifest = json.loads(
                (first_root / "source-manifest.json").read_text(encoding="utf-8")
            )
            self.assertEqual(GENERATOR_VERSION, manifest["generatorVersion"])
            self.assertEqual(82, manifest["seed"])
            self.assertEqual(8, manifest["count"])

    def test_both_classes_pass_image_and_dataset_quality_gates(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            for offset, weapon_class in enumerate(
                ("one-handed-sword", "greatsword")
            ):
                source = root / f"source-{weapon_class}"
                prepared = root / f"prepared-{weapon_class}"
                generated = generate_procedural_weapon_sources(
                    source,
                    weapon_class=weapon_class,
                    count=12,
                    seed=200 + offset,
                )

                for item in generated:
                    with Image.open(source / item.image) as image:
                        rgba = image.convert("RGBA")
                        self.assertEqual((CANVAS_WIDTH, CANVAS_HEIGHT), rgba.size)
                        self.assertTrue(has_sufficient_transparency(rgba))
                        self.assertTrue(has_single_large_component(rgba))
                        self.assertTrue(has_upright_weapon_silhouette(rgba))

                result = prepare_lora_dataset(
                    source,
                    prepared,
                    weapon_class=weapon_class,
                    trigger_token="scrlweapon",
                )
                self.assertEqual(12, len(result.accepted))
                self.assertFalse(result.rejected)

    def test_existing_output_is_never_overwritten(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            output = Path(temporary) / "existing"
            output.mkdir()

            with self.assertRaisesRegex(ValueError, "must not already exist"):
                generate_procedural_weapon_sources(
                    output,
                    weapon_class="greatsword",
                    count=4,
                )


if __name__ == "__main__":
    unittest.main()
