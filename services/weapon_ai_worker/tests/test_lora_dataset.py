from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

try:
    from PIL import Image, ImageDraw

    from services.weapon_ai_worker.lora_dataset import prepare_lora_dataset
except ImportError:  # pragma: no cover - dependency-free test run
    Image = None
    ImageDraw = None
    prepare_lora_dataset = None


@unittest.skipIf(Image is None, "Pillow is optional outside the AI worker environment")
class LoraDatasetTests(unittest.TestCase):
    def test_prepares_valid_images_and_rejects_duplicates_and_collages(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            source = root / "source"
            output = root / "prepared"
            source.mkdir()

            sword = self._transparent_sword()
            sword.save(source / "Sun Blade.png")
            sword.save(source / "duplicate.png")
            (source / "Sun Blade.txt").write_text(
                "golden sun motif with a simple steel edge", encoding="utf-8"
            )
            self._wide_connected_collage().save(source / "collage.png")

            result = prepare_lora_dataset(
                source,
                output,
                weapon_class="one-handed-sword",
                trigger_token="scrlweapon",
            )

            self.assertEqual(1, len(result.accepted))
            self.assertEqual(2, len(result.rejected))
            self.assertEqual(
                {"duplicate image", "weapon silhouette is not narrow and upright"},
                {record.reason for record in result.rejected},
            )
            prepared = result.accepted[0]
            self.assertIn("scrlweapon, one single weapon", prepared.caption)
            self.assertIn("golden sun motif", prepared.caption)

            with Image.open(output / prepared.image) as normalized:
                self.assertEqual("RGB", normalized.mode)
                self.assertEqual((512, 768), normalized.size)
                self.assertEqual((255, 255, 255), normalized.getpixel((0, 0)))

            manifest = [
                json.loads(line)
                for line in (output / "manifest.jsonl").read_text(
                    encoding="utf-8"
                ).splitlines()
            ]
            self.assertEqual(prepared.caption, manifest[0]["caption"])
            report = json.loads(
                (output / "dataset-report.json").read_text(encoding="utf-8")
            )
            self.assertEqual("source", report["sourceDirectory"])
            self.assertEqual(1, report["acceptedCount"])
            self.assertEqual(2, report["rejectedCount"])

    def test_removes_plain_edge_connected_background(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            source = root / "source"
            output = root / "prepared"
            source.mkdir()
            opaque = Image.new("RGB", (160, 240), (255, 255, 255))
            draw = ImageDraw.Draw(opaque)
            draw.rectangle((70, 20, 90, 205), fill=(30, 35, 45))
            draw.rectangle((48, 180, 112, 194), fill=(30, 35, 45))
            opaque.save(source / "opaque-sword.jpg", quality=100)

            result = prepare_lora_dataset(
                source,
                output,
                weapon_class="one-handed-sword",
                trigger_token="scrlweapon",
            )

            self.assertEqual(1, len(result.accepted))
            self.assertFalse(result.rejected)

    def test_rejects_invalid_caption_without_aborting_other_images(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            source = root / "source"
            output = root / "prepared"
            source.mkdir()
            self._transparent_sword().save(source / "bad-caption.png")
            (source / "bad-caption.txt").write_text("x" * 241, encoding="utf-8")
            self._transparent_sword(color=(50, 100, 180, 255)).save(
                source / "valid.png"
            )

            result = prepare_lora_dataset(
                source,
                output,
                weapon_class="greatsword",
                trigger_token="scrlweapon",
            )

            self.assertEqual(1, len(result.accepted))
            self.assertEqual("caption sidecar is invalid", result.rejected[0].reason)

    def test_does_not_overwrite_existing_output(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            source = root / "source"
            output = root / "prepared"
            source.mkdir()
            output.mkdir()

            with self.assertRaisesRegex(ValueError, "must not already exist"):
                prepare_lora_dataset(
                    source,
                    output,
                    weapon_class="one-handed-sword",
                    trigger_token="scrlweapon",
                )

    @staticmethod
    def _transparent_sword(color: tuple[int, int, int, int] = (80, 90, 110, 255)):
        image = Image.new("RGBA", (120, 240), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        draw.rectangle((52, 18, 68, 210), fill=color)
        draw.rectangle((35, 178, 85, 192), fill=color)
        return image

    @staticmethod
    def _wide_connected_collage():
        image = Image.new("RGBA", (240, 240), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        draw.rectangle((35, 18, 55, 215), fill=(80, 90, 110, 255))
        draw.rectangle((185, 18, 205, 215), fill=(80, 90, 110, 255))
        draw.rectangle((45, 108, 195, 126), fill=(80, 90, 110, 255))
        return image


if __name__ == "__main__":
    unittest.main()
