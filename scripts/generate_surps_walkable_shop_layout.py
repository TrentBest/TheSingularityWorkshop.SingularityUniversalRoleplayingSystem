#!/usr/bin/env python3
"""Generate the canonical, revision-pinned spatial placement projection for the walkable SURPS shop.

SURPS owns experience placement and stable display-instance identity. This file does not
contain Renderer observer policy, Visualize resources, collision truth, or GPU commands.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_CATALOGUE = ROOT / "docs" / "assets" / "game-store-catalog.json"
DEFAULT_OUTPUT = ROOT / "docs" / "assets" / "generated" / "surps-walkable-shop-layout.json"


def build_layout(catalogue_bytes: bytes, source_revision: str) -> dict:
    catalogue = json.loads(catalogue_bytes)
    if catalogue.get("schemaVersion") != 1 or not isinstance(catalogue.get("books"), list):
        raise ValueError("Unsupported SURPS game-shop catalogue schema.")
    books = catalogue["books"]
    ids = [book.get("id") for book in books]
    if not books or any(not isinstance(value, str) or not value.strip() for value in ids):
        raise ValueError("The canonical catalogue must contain books with non-empty IDs.")
    if len(ids) != len(set(ids)):
        raise ValueError("The canonical catalogue contains duplicate book IDs.")
    if len(books) > 30:
        raise ValueError("The current two-wall shelf layout supports at most 30 volumes per wall.")

    instances = []
    for wall_side, side in (("left", -1), ("right", 1)):
        for index, book in enumerate(books):
            row, column = index % 3, index // 3
            x = side * 5.65 - side * 0.13
            y = 0.88 + row * 0.95
            z = -5.0 + column * 1.05
            instances.append({
                "sceneEntityId": f"surps.shop.book-display.{wall_side}.{book['id']}",
                "bookId": book["id"],
                "wallSide": wall_side,
                "position": {"x": x, "y": y, "z": z},
                "bounds": {
                    "minX": x - 0.19, "maxX": x + 0.19,
                    "minY": y - 0.38, "maxY": y + 0.38,
                    "minZ": z - 0.27, "maxZ": z + 0.27,
                },
                "affordances": ["inspect", "take"],
            })

    return {
        "schema": "surps.walkable-shop-layout.v1",
        "source": "docs/assets/game-store-catalog.json",
        "sourceRevision": source_revision,
        "catalogueSha256": hashlib.sha256(catalogue_bytes).hexdigest(),
        "coordinateFrame": "surps.shop-floor",
        "units": "metres",
        "placementPolicy": "two-wall-shelf-v1",
        "instances": instances,
    }


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--catalogue", type=Path, default=DEFAULT_CATALOGUE)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    source_revision = os.environ.get("SURPS_SOURCE_REVISION", "")
    if not source_revision:
        raise SystemExit("SURPS_SOURCE_REVISION must pin the source revision for this layout.")
    payload = build_layout(args.catalogue.read_bytes(), source_revision)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    encoded = json.dumps(payload, indent=2, ensure_ascii=False) + "\n"
    args.output.write_text(encoded, encoding="utf-8")
    print(f"Walkable shop scene instances: {len(payload['instances'])}")
    print(f"Catalogue SHA-256: {payload['catalogueSha256']}")
    print(f"Source revision: {source_revision}")
    print(f"Layout manifest: {args.output}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
