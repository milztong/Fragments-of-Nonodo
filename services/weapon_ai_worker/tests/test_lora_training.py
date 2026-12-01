from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

try:
    import PIL

    from services.weapon_ai_worker.lora_dataset import prepare_lora_dataset
    from services.weapon_ai_worker.lora_training import (
        LoraTrainingSettings,
        create_training_plan,
        write_training_plan,
    )
    from services.weapon_ai_worker.procedural_sources import (
        generate_procedural_weapon_sources,
    )
except ImportError:  # pragma: no cover - dependency-free test run
    PIL = None


@unittest.skipIf(PIL is None, "Pillow is optional outside the AI worker environment")
class LoraTrainingPlanTests(unittest.TestCase):
    def test_builds_reproducible_plan_without_private_paths(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            dataset = self._prepared_dataset(root)
            settings = LoraTrainingSettings(
                dataset_directories=(dataset,),
                output_directory=root / "model",
                feature_cache_directory=root / "cache",
                max_train_steps=20,
                checkpoint_steps=10,
                max_samples=2,
            )

            first = create_training_plan(settings)
            second = create_training_plan(settings)

            self.assertEqual(first.dataset_fingerprint, second.dataset_fingerprint)
            self.assertEqual(2, len(first.samples))
            record = first.public_record()
            self.assertEqual([512, 768], record["trainingResolution"])
            self.assertEqual(["one-handed-sword"], record["weaponClasses"])
            self.assertEqual("scrlweapon", record["triggerToken"])
            self.assertNotIn(str(root), json.dumps(record))

    def test_detects_caption_tampering(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            dataset = self._prepared_dataset(root)
            caption = next(dataset.glob("*.txt"))
            caption.write_text("changed after preparation\n", encoding="utf-8")

            with self.assertRaisesRegex(ValueError, "Caption file and manifest disagree"):
                create_training_plan(
                    LoraTrainingSettings(
                        dataset_directories=(dataset,),
                        output_directory=root / "model",
                        feature_cache_directory=root / "cache",
                        max_train_steps=20,
                        checkpoint_steps=10,
                    )
                )

    def test_requires_explicit_resume_for_existing_output(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            dataset = self._prepared_dataset(root)
            output = root / "model"
            output.mkdir()

            with self.assertRaisesRegex(ValueError, "use --resume explicitly"):
                create_training_plan(
                    LoraTrainingSettings(
                        dataset_directories=(dataset,),
                        output_directory=output,
                        feature_cache_directory=root / "cache",
                        max_train_steps=20,
                        checkpoint_steps=10,
                    )
                )

    @staticmethod
    def _prepared_dataset(root: Path) -> Path:
        source = root / "source"
        prepared = root / "prepared"
        generate_procedural_weapon_sources(
            source,
            weapon_class="one-handed-sword",
            count=3,
            seed=10,
        )
        prepare_lora_dataset(
            source,
            prepared,
            weapon_class="one-handed-sword",
            trigger_token="scrlweapon",
        )
        return prepared


if __name__ == "__main__":
    unittest.main()
