from __future__ import annotations

import json
import struct
import threading
import unittest
import urllib.error
import urllib.request
from pathlib import Path

from services.weapon_ai_worker.contracts import RequestValidationError, parse_generation_request
from services.weapon_ai_worker.engine import (
    EngineBusyError,
    GeneratedImage,
    InvalidGeneratedImageError,
    PlaceholderWeaponEngine,
    RetryingWeaponImageEngine,
)
from services.weapon_ai_worker.engine_factory import create_engine
from services.weapon_ai_worker.prompting import build_prompt
from services.weapon_ai_worker.request_candidates import build_candidate_payload
from services.weapon_ai_worker.server import create_server


def valid_payload() -> dict[str, object]:
    return {
        "formatVersion": 2,
        "requestId": "weapon-request-001",
        "weaponClassId": "weapon.one-handed-sword",
        "rigProfile": "Blade",
        "shapeDescription": (
            "Exactly one complete medieval arming sword. Blade points straight upward. "
            "Crossguard above a visible leather grip and pommel at bottom."
        ),
        "theme": "Solar knight",
        "material": "Polished steel and amber",
        "rarity": "Rare",
        "colorPalette": ["#F5F2DC", "#F2B84B", "#334455"],
        "canvas": {"width": 512, "height": 1024, "orientation": "Portrait"},
        "allowedBounds": {"x": 0.08, "y": 0.03, "width": 0.84, "height": 0.94},
        "gripArea": {"x": 0.42, "y": 0.03, "width": 0.16, "height": 0.1},
        "outlineStyle": "Clean",
        "lightDirection": "UpperLeft",
        "variationSeed": 42,
    }


class ContractTests(unittest.TestCase):
    def test_candidate_payload_changes_only_identity_and_seed(self) -> None:
        source = valid_payload()

        candidate = build_candidate_payload(source, 99)

        self.assertEqual("weapon-request-001-seed-99", candidate["requestId"])
        self.assertEqual(99, candidate["variationSeed"])
        self.assertEqual(source["theme"], candidate["theme"])
        self.assertEqual("weapon-request-001", source["requestId"])

    def test_default_engine_factory_does_not_import_sdxl_dependencies(self) -> None:
        self.assertIsInstance(create_engine("placeholder"), PlaceholderWeaponEngine)

    def test_lora_requires_sdxl_engine(self) -> None:
        with self.assertRaisesRegex(ValueError, "require the SDXL engine"):
            create_engine("placeholder", lora_directory=Path("weapon-lora"))

    def test_rejected_image_diagnostics_require_sdxl_engine(self) -> None:
        with self.assertRaisesRegex(ValueError, "diagnostics require the SDXL engine"):
            create_engine("placeholder", rejected_output_directory=Path("diagnostics"))

    def test_sdxl_lora_uses_validated_default_scale(self) -> None:
        engine = create_engine("sdxl", lora_directory=Path("weapon-lora-v1"))

        self.assertEqual(
            "stabilityai/stable-diffusion-xl-base-1.0+weapon-lora-v1@1.00",
            engine.model_name,
        )

    def test_sdxl_lora_identity_does_not_expose_absolute_path(self) -> None:
        engine = create_engine(
            "sdxl",
            lora_directory=Path("models") / "weapon-lora-v1",
            lora_scale=0.75,
        )

        self.assertEqual("local-diffusers-lora", engine.provider_name)
        self.assertEqual(
            "stabilityai/stable-diffusion-xl-base-1.0+weapon-lora-v1@0.75",
            engine.model_name,
        )

    def test_valid_request_builds_presentation_only_prompt(self) -> None:
        request = parse_generation_request(valid_payload())

        prompt = build_prompt(request)

        self.assertIn("Solar knight", prompt)
        self.assertIn("pure white background", prompt)
        self.assertIn("Exactly one complete medieval arming sword", prompt)
        self.assertIn("leather grip and pommel at bottom", prompt)
        self.assertIn("One single weapon only, no duplicates", prompt)
        self.assertLessEqual(len(prompt.split()), 70)
        self.assertNotIn("damage", prompt.lower())

    def test_unknown_field_is_rejected(self) -> None:
        payload = valid_payload()
        payload["damage"] = 999

        with self.assertRaises(RequestValidationError):
            parse_generation_request(payload)

    def test_future_weapon_class_can_reuse_an_existing_rig_profile(self) -> None:
        payload = valid_payload()
        payload["weaponClassId"] = "weapon.future-rapier"
        payload["shapeDescription"] = "Exactly one complete narrow rapier."

        request = parse_generation_request(payload)

        self.assertEqual("weapon.future-rapier", request.weapon_class_id)
        self.assertEqual("Blade", request.rig_profile)

    def test_invalid_weapon_class_id_is_rejected(self) -> None:
        payload = valid_payload()
        payload["weaponClassId"] = "Weapon.Future_Axe"

        with self.assertRaises(RequestValidationError):
            parse_generation_request(payload)

    def test_optional_seed_and_unprefixed_colors_match_shared_contract(self) -> None:
        payload = valid_payload()
        del payload["variationSeed"]
        payload["colorPalette"] = ["f5f2dc", "F2B84B"]

        request = parse_generation_request(payload)

        self.assertIsNone(request.variation_seed)
        self.assertEqual(("#F5F2DC", "#F2B84B"), request.color_palette)

    def test_seed_must_fit_shared_32_bit_contract(self) -> None:
        payload = valid_payload()
        payload["variationSeed"] = 2_147_483_648

        with self.assertRaises(RequestValidationError):
            parse_generation_request(payload)

    def test_placeholder_engine_returns_rgba_png_with_requested_dimensions(self) -> None:
        image = PlaceholderWeaponEngine().generate(parse_generation_request(valid_payload()))

        self.assertEqual(b"\x89PNG\r\n\x1a\n", image.png_bytes[:8])
        width, height, bit_depth, color_type = struct.unpack(">IIBB", image.png_bytes[16:26])
        self.assertEqual((512, 1024, 8, 6), (width, height, bit_depth, color_type))
        self.assertEqual("procedural-placeholder-v1", image.model)

    def test_retry_engine_uses_new_deterministic_seeds_for_quality_failures(self) -> None:
        class RejectTwiceEngine(PlaceholderWeaponEngine):
            def __init__(self) -> None:
                self.seeds: list[int | None] = []

            def generate(self, request):  # type: ignore[no-untyped-def]
                self.seeds.append(request.variation_seed)
                if len(self.seeds) < 3:
                    raise InvalidGeneratedImageError("invalid candidate")
                return super().generate(request)

        inner = RejectTwiceEngine()
        engine = RetryingWeaponImageEngine(inner, maximum_attempts=4)

        image = engine.generate(parse_generation_request(valid_payload()))

        self.assertEqual(42, inner.seeds[0])
        self.assertEqual(3, len(set(inner.seeds)))
        self.assertEqual(inner.seeds[-1], image.variation_seed)
        self.assertEqual(3, image.attempt_count)

    def test_retry_engine_reports_exhausted_quality_attempts(self) -> None:
        class AlwaysInvalidEngine(PlaceholderWeaponEngine):
            def generate(self, request):  # type: ignore[no-untyped-def]
                raise InvalidGeneratedImageError("invalid candidate")

        engine = RetryingWeaponImageEngine(AlwaysInvalidEngine(), maximum_attempts=2)

        with self.assertRaisesRegex(InvalidGeneratedImageError, "after 2 attempts"):
            engine.generate(parse_generation_request(valid_payload()))

    def test_retry_engine_does_not_hide_operational_failures(self) -> None:
        class BrokenEngine(PlaceholderWeaponEngine):
            def __init__(self) -> None:
                self.calls = 0

            def generate(self, request):  # type: ignore[no-untyped-def]
                self.calls += 1
                raise RuntimeError("device failed")

        inner = BrokenEngine()
        engine = RetryingWeaponImageEngine(inner, maximum_attempts=4)

        with self.assertRaisesRegex(RuntimeError, "device failed"):
            engine.generate(parse_generation_request(valid_payload()))
        self.assertEqual(1, inner.calls)


class HttpContractTests(unittest.TestCase):
    def test_invalid_generated_image_returns_retryable_quality_error(self) -> None:
        class InvalidOutputEngine(PlaceholderWeaponEngine):
            def generate(self, request):  # type: ignore[no-untyped-def]
                raise InvalidGeneratedImageError("duplicate weapon")

        server = create_server("127.0.0.1", 0, InvalidOutputEngine())
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            request = urllib.request.Request(
                f"http://127.0.0.1:{server.server_port}/v1/weapons/generate",
                data=json.dumps(valid_payload()).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )

            with self.assertRaises(urllib.error.HTTPError) as context:
                urllib.request.urlopen(request, timeout=5)

            self.assertEqual(422, context.exception.code)
            self.assertEqual({"error": "invalid_output"}, json.loads(context.exception.read()))
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)

    def test_generate_endpoint_returns_png_and_version_headers(self) -> None:
        server = create_server("127.0.0.1", 0)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            body = json.dumps(valid_payload()).encode("utf-8")
            request = urllib.request.Request(
                f"http://127.0.0.1:{server.server_port}/v1/weapons/generate",
                data=body,
                headers={"Content-Type": "application/json"},
                method="POST",
            )

            with urllib.request.urlopen(request, timeout=5) as response:
                self.assertEqual("image/png", response.headers.get_content_type())
                self.assertEqual("local-ai-worker", response.headers["X-Weapon-Provider"])
                self.assertEqual("procedural-placeholder-v1", response.headers["X-Weapon-Model"])
                self.assertEqual("42", response.headers["X-Weapon-Seed"])
                self.assertEqual("1", response.headers["X-Weapon-Attempts"])
                self.assertTrue(response.read().startswith(b"\x89PNG"))
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)

    def test_busy_engine_returns_retryable_service_unavailable(self) -> None:
        class BusyEngine(PlaceholderWeaponEngine):
            def generate(self, request):  # type: ignore[no-untyped-def]
                raise EngineBusyError("busy")

        server = create_server("127.0.0.1", 0, BusyEngine())
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            request = urllib.request.Request(
                f"http://127.0.0.1:{server.server_port}/v1/weapons/generate",
                data=json.dumps(valid_payload()).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )

            with self.assertRaises(urllib.error.HTTPError) as context:
                urllib.request.urlopen(request, timeout=5)

            self.assertEqual(503, context.exception.code)
            self.assertEqual({"error": "engine_busy"}, json.loads(context.exception.read()))
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)


if __name__ == "__main__":
    unittest.main()
