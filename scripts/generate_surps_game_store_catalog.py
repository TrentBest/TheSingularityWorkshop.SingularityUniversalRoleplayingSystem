#!/usr/bin/env python3
"""Publish the complete SURPS master rulebook backlog as a compact store catalogue."""
from __future__ import annotations

import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / ".surps" / "rulebook-backlog.json"
OUTPUT = ROOT / "docs" / "assets" / "game-store-catalog.json"
FIELDS = ("id", "title", "category", "lod", "status", "ownerRepository", "bookUrl", "sourcePath", "descriptorPath", "scope")


def build_catalogue() -> dict:
    source = json.loads(SOURCE.read_text(encoding="utf-8"))
    books = source.get("books")
    if not isinstance(books, list):
        raise ValueError("SURPS rulebook backlog must contain a books array")
    entries = []
    seen = set()
    for book in books:
        if not isinstance(book, dict):
            raise ValueError("Every backlog book must be an object")
        entry = {field: book.get(field) for field in FIELDS}
        if not isinstance(entry["id"], str) or not entry["id"].strip():
            raise ValueError("Every book requires a stable id")
        if entry["id"] in seen:
            raise ValueError(f"Duplicate book id: {entry['id']}")
        seen.add(entry["id"])
        if not isinstance(entry["title"], str) or not entry["title"].strip():
            raise ValueError(f"Book {entry['id']} requires a title")
        entries.append(entry)
    return {
        "schemaVersion": 1,
        "source": ".surps/rulebook-backlog.json",
        "generatedFrom": "SURPS master rulebook backlog",
        "books": entries,
    }


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    expected = json.dumps(build_catalogue(), indent=2, ensure_ascii=False) + "\n"
    if args.check:
        if not OUTPUT.is_file() or OUTPUT.read_text(encoding="utf-8") != expected:
            raise SystemExit("SURPS game store catalogue is stale; run scripts/generate_surps_game_store_catalog.py")
        print(f"Game store catalogue is current ({len(build_catalogue()['books'])} books).")
        return 0
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(expected, encoding="utf-8", newline="\n")
    print(f"Generated {OUTPUT.relative_to(ROOT)} ({len(build_catalogue()['books'])} books).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
