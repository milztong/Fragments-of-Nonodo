from __future__ import annotations

import unittest

try:
    from PIL import Image, ImageDraw

    from services.weapon_ai_worker.background import (
        has_single_large_component,
        has_sufficient_transparency,
        has_upright_weapon_silhouette,
    )
except ModuleNotFoundError:
    Image = None  # type: ignore[assignment]
    ImageDraw = None  # type: ignore[assignment]


@unittest.skipIf(Image is None, "Pillow is only installed in the optional SDXL environment.")
class BackgroundQualityTests(unittest.TestCase):
    def test_single_large_weapon_shape_is_accepted(self) -> None:
        image = Image.new("RGBA", (100, 200), (0, 0, 0, 0))
        ImageDraw.Draw(image).rectangle((40, 10, 60, 190), fill=(255, 255, 255, 255))

        self.assertTrue(has_sufficient_transparency(image))
        self.assertTrue(has_single_large_component(image))

    def test_two_large_weapon_shapes_are_rejected(self) -> None:
        image = Image.new("RGBA", (100, 200), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        draw.rectangle((10, 10, 30, 190), fill=(255, 255, 255, 255))
        draw.rectangle((70, 10, 90, 190), fill=(255, 255, 255, 255))

        self.assertFalse(has_single_large_component(image))

    def test_connected_multi_weapon_sheet_is_rejected_by_silhouette(self) -> None:
        image = Image.new("RGBA", (200, 200), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        for left in (12, 60, 108, 156):
            draw.rectangle((left, 55, left + 22, 190), fill=(255, 255, 255, 255))
        draw.rectangle((8, 70, 190, 85), fill=(255, 255, 255, 255))

        self.assertTrue(has_single_large_component(image))
        self.assertFalse(has_upright_weapon_silhouette(image))

    def test_upright_weapon_silhouette_is_accepted(self) -> None:
        image = Image.new("RGBA", (100, 200), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        draw.rectangle((44, 12, 56, 190), fill=(255, 255, 255, 255))
        draw.rectangle((24, 145, 76, 156), fill=(255, 255, 255, 255))

        self.assertTrue(has_upright_weapon_silhouette(image))

    def test_opaque_backdrop_is_rejected(self) -> None:
        image = Image.new("RGBA", (100, 200), (30, 30, 30, 255))

        self.assertFalse(has_sufficient_transparency(image))

    def test_large_connected_backdrop_remnant_is_rejected(self) -> None:
        image = Image.new("RGBA", (100, 200), (0, 0, 0, 0))
        ImageDraw.Draw(image).rectangle((0, 0, 59, 199), fill=(30, 30, 30, 255))

        self.assertFalse(has_sufficient_transparency(image))


if __name__ == "__main__":
    unittest.main()
