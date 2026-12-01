from __future__ import annotations

import hashlib
import logging
from dataclasses import dataclass
from dataclasses import replace
from typing import Iterator, Protocol

from .contracts import GenerationRequest
from .png_renderer import render_placeholder_png
from .prompting import build_prompt


class EngineBusyError(RuntimeError):
    """Raised when another generation monopolizes the local model."""


class InvalidGeneratedImageError(RuntimeError):
    """Raised when model output violates the presentation-only quality contract."""


@dataclass(frozen=True)
class GeneratedImage:
    png_bytes: bytes
    provider: str
    model: str
    provider_request_id: str
    prompt: str
    variation_seed: int | None = None
    attempt_count: int = 1


class WeaponImageEngine(Protocol):
    @property
    def provider_name(self) -> str: ...

    @property
    def model_name(self) -> str: ...

    def load(self) -> None: ...

    def generate(self, request: GenerationRequest) -> GeneratedImage: ...


class PlaceholderWeaponEngine:
    """Dependency-free engine used to verify the full local integration contract."""

    @property
    def provider_name(self) -> str:
        return "local-ai-worker"

    @property
    def model_name(self) -> str:
        return "procedural-placeholder-v1"

    def load(self) -> None:
        """Match the engine lifecycle without requiring startup work."""

    def generate(self, request: GenerationRequest) -> GeneratedImage:
        prompt = build_prompt(request)
        return GeneratedImage(
            png_bytes=render_placeholder_png(request),
            provider=self.provider_name,
            model=self.model_name,
            provider_request_id=request.request_id,
            prompt=prompt,
            variation_seed=request.variation_seed,
        )


class RetryingWeaponImageEngine:
    """Retry only presentation-quality failures with deterministic alternative seeds."""

    MAXIMUM_ATTEMPTS = 8
    MAXIMUM_SEED = 2_147_483_647

    def __init__(self, engine: WeaponImageEngine, maximum_attempts: int) -> None:
        if engine is None:
            raise ValueError("engine is required.")
        if not 1 <= maximum_attempts <= self.MAXIMUM_ATTEMPTS:
            raise ValueError(
                f"maximum_attempts must be between one and {self.MAXIMUM_ATTEMPTS}."
            )
        self._engine = engine
        self._maximum_attempts = maximum_attempts

    @property
    def provider_name(self) -> str:
        return self._engine.provider_name

    @property
    def model_name(self) -> str:
        return self._engine.model_name

    def load(self) -> None:
        self._engine.load()

    def generate(self, request: GenerationRequest) -> GeneratedImage:
        last_error: InvalidGeneratedImageError | None = None
        for attempt_count, seed in enumerate(_candidate_seeds(request), start=1):
            if attempt_count > self._maximum_attempts:
                break
            candidate_request = replace(request, variation_seed=seed)
            try:
                generated = self._engine.generate(candidate_request)
                return replace(
                    generated,
                    variation_seed=seed,
                    attempt_count=attempt_count,
                )
            except InvalidGeneratedImageError as exception:
                last_error = exception
                logging.info(
                    "Weapon candidate %s/%s rejected for request %s: %s",
                    attempt_count,
                    self._maximum_attempts,
                    request.request_id,
                    exception,
                )

        assert last_error is not None
        raise InvalidGeneratedImageError(
            f"No valid weapon candidate after {self._maximum_attempts} attempts; "
            f"last rejection: {last_error}"
        ) from last_error


def _candidate_seeds(request: GenerationRequest) -> Iterator[int]:
    """Yield a stable, collision-free sequence while keeping the requested seed first."""
    if request.variation_seed is not None:
        first_seed = request.variation_seed
    else:
        digest = hashlib.sha256(request.request_id.encode("utf-8")).digest()
        first_seed = int.from_bytes(digest[:4], "big") & RetryingWeaponImageEngine.MAXIMUM_SEED

    used: set[int] = set()
    candidate = first_seed
    attempt_index = 0
    while True:
        while candidate in used:
            candidate = (candidate + 1) & RetryingWeaponImageEngine.MAXIMUM_SEED
        used.add(candidate)
        yield candidate
        attempt_index += 1
        digest = hashlib.sha256(
            f"{request.request_id}:{first_seed}:{attempt_index}".encode("utf-8")
        ).digest()
        candidate = int.from_bytes(digest[:4], "big") & RetryingWeaponImageEngine.MAXIMUM_SEED
