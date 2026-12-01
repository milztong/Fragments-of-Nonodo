"""Build the small Unity catalogue for the FFBE development sprite browser."""

from __future__ import annotations

import argparse
import json
import re
import zipfile
from collections import defaultdict
from pathlib import Path


GIF_PATTERN = re.compile(r"/unit_(\d+)_(.+)_opac\.gif$", re.IGNORECASE)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    with zipfile.ZipFile(args.archive) as archive:
        catalog_name = next(
            name for name in archive.namelist() if name.endswith("/catalog/unit_master.json")
        )
        source = json.loads(archive.read(catalog_name))
        names: dict[str, tuple[str, str]] = {}
        for unit in source.get("units", []):
            unit_id = str(unit.get("original_id") or unit.get("master_id") or "")
            if not unit_id:
                continue
            name = unit.get("name") or f"Unit {unit_id}"
            series = unit.get("series") or "Unbekannte Serie"
            current = names.get(unit_id)
            if current is None or current[0].startswith("Unit "):
                names[unit_id] = (name, series)

        animations: dict[str, list[dict[str, str]]] = defaultdict(list)
        for entry in archive.namelist():
            match = GIF_PATTERN.search(entry)
            if match is None:
                continue
            unit_id, animation = match.groups()
            animations[unit_id].append({"key": animation.lower(), "entry": entry})

    units = []
    for unit_id in sorted(animations, key=lambda value: int(value)):
        name, series = names.get(unit_id, (f"Unit {unit_id}", "Unbekannte Serie"))
        units.append(
            {
                "id": unit_id,
                "name": name,
                "series": series,
                "animations": sorted(animations[unit_id], key=lambda item: item["key"]),
            }
        )

    payload = {"version": 1, "units": units}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(payload, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"Wrote {len(units)} units and {sum(len(x['animations']) for x in units)} animations")


if __name__ == "__main__":
    main()
