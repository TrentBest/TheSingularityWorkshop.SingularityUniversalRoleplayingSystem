from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = ROOT / "docs" / "game-store.html"
CATALOG = ROOT / "docs" / "assets" / "game-store-catalog.json"
BACKLOG = ROOT / ".surps" / "rulebook-backlog.json"


class GameStoreTests(unittest.TestCase):
    def test_complete_master_backlog_is_on_the_virtual_shelves(self) -> None:
        source = json.loads(BACKLOG.read_text(encoding="utf-8"))
        catalogue = json.loads(CATALOG.read_text(encoding="utf-8"))
        self.assertEqual(catalogue["schemaVersion"], 1)
        self.assertEqual(
            [book["id"] for book in catalogue["books"]],
            [book["id"] for book in source["books"]],
        )
        self.assertEqual(len(catalogue["books"]), len(source["books"]))
        self.assertTrue(all(book["title"] and book["category"] for book in catalogue["books"]))

    def test_catalogue_is_generated_from_the_single_backlog_authority(self) -> None:
        generator = (ROOT / "scripts" / "generate_surps_game_store_catalog.py").read_text(encoding="utf-8")
        self.assertIn('.surps" / "rulebook-backlog.json', generator)
        self.assertIn('"docs" / "assets" / "game-store-catalog.json"', generator)
        self.assertIn("Duplicate book id", generator)

    def test_store_is_linked_from_the_pages_entrypoint_and_loads_full_catalogue(self) -> None:
        landing = (ROOT / "docs" / "index.html").read_text(encoding="utf-8")
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn('href="game-store.html"', landing)
        self.assertIn('fetch("assets/game-store-catalog.json")', page)
        self.assertIn('id="core-shelf"', page)
        self.assertIn('id="domain-shelf"', page)
        self.assertIn('id="planned-shelf"', page)

    def test_virtual_checkout_and_table_serialization_are_local_only(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("Pay with pretend credits", page)
        self.assertIn("No real payment", page)
        self.assertIn("surps.game-store.adventure.v1", page)
        self.assertIn("schemaVersion:1", page)
        self.assertIn("Export adventure JSON", page)
        self.assertIn("localStorage.setItem", page)
        self.assertNotIn("stripe.com", page.lower())
        self.assertNotIn("paypal.com", page.lower())

    def test_table_can_be_populated_and_removed_without_claiming_runtime_authority(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("placeMini", page)
        self.assertIn("renderTable", page)
        self.assertIn("miniatures:placed.map", page)
        self.assertIn("not yet a shared campaign server", page)
        self.assertIn("physical miniatures, dice, and notes", page)


if __name__ == "__main__":
    unittest.main()
