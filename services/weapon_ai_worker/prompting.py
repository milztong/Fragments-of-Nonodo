from __future__ import annotations

from .contracts import GenerationRequest

def build_prompt(request: GenerationRequest) -> str:
    """Build the versioned, presentation-only prompt used by image engines."""
    return (
        "One single weapon only, no duplicates. "
        f"{request.shape_description} "
        f"{request.theme}. {request.material}. {request.outline_style} outline. "
        "Centered vertical silhouette, front view, isolated game icon, "
        "pure white background, no shadow."
    )


NEGATIVE_PROMPT = (
    "person, character, hand, pair, twins, multiple weapons, duplicate, repeated object, "
    "collection, variations, "
    "concept sheet, sprite sheet, contact sheet, collage, grid, panels, text, logo, "
    "interface, scenery, frame, cropped, missing handle, double-ended weapon, "
    "blade at bottom, upside down, diagonal weapon, spear, busy background"
)
