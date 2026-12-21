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
DEFAULT_PARTICIPATION = ROOT / ".surps" / "participation.json"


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

    participation = json.loads(DEFAULT_PARTICIPATION.read_text(encoding="utf-8"))
    surps_books = participation.get("books", [])
    cover_paths = {item["id"]: item.get("coverPath") for item in surps_books if isinstance(item, dict) and item.get("id")}
    for book_id, cover_path in cover_paths.items():
        if cover_path and not (ROOT / cover_path).is_file():
            raise FileNotFoundError(f"SURPS book '{book_id}' declares missing cover asset '{cover_path}'.")

    instances = []
    # One canonical display per book, distributed across four department walls.
    # The shelves are deliberately separated by a broad central play floor.
    wall_sides = ("left", "right", "front", "back")
    for index, book in enumerate(books):
        wall_side = wall_sides[index % len(wall_sides)]
        slot = index // len(wall_sides)
        row = slot % 4
        column = slot // 4
        y = 0.92 + row * 0.98
        offset = -8.6 + column * 0.62
        if wall_side == "left":
            x, z, facing = -10.35, offset, "east"
        elif wall_side == "right":
            x, z, facing = 10.35, offset, "west"
        elif wall_side == "front":
            x, z, facing = offset, 10.35, "north"
        else:
            x, z, facing = offset, -10.35, "south"
        instances.append({
            "sceneEntityId": f"surps.shop.book-display.{wall_side}.{book['id']}",
            "bookId": book["id"],
            "coverAssetPath": cover_paths.get(book["id"]),
            "wallSide": wall_side,
            "facing": facing,
            "position": {"x": x, "y": y, "z": z},
            "bounds": {
                "minX": x - 0.22, "maxX": x + 0.22,
                "minY": y - 0.40, "maxY": y + 0.40,
                "minZ": z - 0.18, "maxZ": z + 0.18,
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
        "placementPolicy": "four-department-wall-single-cover-display-v2",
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
