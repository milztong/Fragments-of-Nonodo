from __future__ import annotations

import hashlib
import json
import tempfile
import unittest
from pathlib import Path

from services.weapon_ai_worker.lora_artifact import load_lora_artifact
from services.weapon_ai_worker.lora_training import MODEL_ID


class LoraArtifactTests(unittest.TestCase):
    def test_loads_complete_hash_bound_artifact(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / "weapon-lora-v1"
            self._write_artifact(root)

            artifact = load_lora_artifact(root)

            self.assertEqual("weapon-lora-v1", artifact.identifier)
            self.assertEqual("scrlweapon", artifact.trigger_token)
            self.assertEqual(800, artifact.completed_steps)

    def test_rejects_tampered_weights(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / "weapon-lora-v1"
            self._write_artifact(root)
            (root / "pytorch_lora_weights.safetensors").write_bytes(b"y" * 1024)

            with self.assertRaisesRegex(ValueError, "hash does not match"):
                load_lora_artifact(root)

    def test_rejects_incomplete_training_run(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / "weapon-lora-v1"
            report = self._write_artifact(root)
            report["completedSteps"] = 700
            (root / "training-report.json").write_text(
                json.dumps(report), encoding="utf-8"
            )

            with self.assertRaisesRegex(ValueError, "training run is incomplete"):
                load_lora_artifact(root)

    @staticmethod
    def _write_artifact(root: Path) -> dict[str, object]:
        root.mkdir()
        weights = b"x" * 1024
        (root / "pytorch_lora_weights.safetensors").write_bytes(weights)
        report: dict[str, object] = {
            "formatVersion": 1,
            "baseModel": MODEL_ID,
            "triggerToken": "scrlweapon",
            "maxTrainSteps": 800,
            "completedSteps": 800,
            "weights": "pytorch_lora_weights.safetensors",
            "weightsBytes": len(weights),
            "weightsSha256": hashlib.sha256(weights).hexdigest(),
        }
        (root / "training-report.json").write_text(
            json.dumps(report), encoding="utf-8"
        )
        return report


if __name__ == "__main__":
    unittest.main()
