from __future__ import annotations

import json
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GENERATOR = ROOT / "scripts" / "generate_surps_walkable_shop_layout.py"
CATALOGUE = ROOT / "docs" / "assets" / "game-store-catalog.json"


class WalkableShopLayoutTests(unittest.TestCase):
    def generate(self, output: Path) -> dict:
        environment = dict(os.environ, SURPS_SOURCE_REVISION="test-source-revision")
        subprocess.run(
            [sys.executable, str(GENERATOR), "--catalogue", str(CATALOGUE), "--output", str(output)],
            cwd=ROOT,
            env=environment,
            check=True,
            capture_output=True,
            text=True,
        )
        return json.loads(output.read_text(encoding="utf-8"))

    def test_layout_is_deterministic_and_pins_exact_catalogue_bytes(self):
        with tempfile.TemporaryDirectory() as temporary:
            first = Path(temporary) / "first.json"
            second = Path(temporary) / "second.json"
            a = self.generate(first)
            b = self.generate(second)
            self.assertEqual(first.read_bytes(), second.read_bytes())
            self.assertEqual(a, b)
            self.assertEqual(a["schema"], "surps.walkable-shop-layout.v1")
            self.assertEqual(a["placementPolicy"], "four-department-wall-single-cover-display-v2")
            self.assertEqual(a["sourceRevision"], "test-source-revision")
            self.assertEqual(len(a["catalogueSha256"]), 64)

    def test_every_book_has_one_stable_inspectable_cover_facing_display(self):
        with tempfile.TemporaryDirectory() as temporary:
            layout = self.generate(Path(temporary) / "layout.json")
        catalogue = json.loads(CATALOGUE.read_text(encoding="utf-8"))
        self.assertEqual(len(layout["instances"]), len(catalogue["books"]))
        scene_ids = [item["sceneEntityId"] for item in layout["instances"]]
        self.assertEqual(len(scene_ids), len(set(scene_ids)))
        for book in catalogue["books"]:
            instances = [item for item in layout["instances"] if item["bookId"] == book["id"]]
            self.assertEqual(len(instances), 1)
            self.assertIn(instances[0]["wallSide"], {"left", "right", "front", "back"})
            self.assertIn(instances[0]["facing"], {"north", "south", "east", "west"})
            self.assertTrue(all(action in instances[0]["affordances"] for action in ("inspect", "take")))

    def test_every_surps_owned_book_has_its_declared_cover_bound_to_a_display(self):
        with tempfile.TemporaryDirectory() as temporary:
            layout = self.generate(Path(temporary) / "layout.json")
        participation = json.loads((ROOT / ".surps" / "participation.json").read_text(encoding="utf-8"))
        displays = {item["bookId"]: item for item in layout["instances"]}
        for book in participation["books"]:
            cover_path = book.get("coverPath")
            self.assertTrue(cover_path, book["id"] + " must declare a book-specific cover")
            self.assertTrue((ROOT / cover_path).is_file(), cover_path)
            self.assertEqual(displays[book["id"]]["coverAssetPath"], cover_path)

    def test_page_consumes_layout_instead_of_recomputing_shelf_positions(self):
        page = (ROOT / "docs" / "game-store-fps.html").read_text(encoding="utf-8")
        self.assertIn('fetch("assets/generated/surps-walkable-shop-layout.json")', page)
        self.assertIn('shopLayout.catalogueSha256!==catalogueDigest', page)
        self.assertIn("placement.sceneEntityId", page)
        self.assertIn("bounds:placement.bounds", page)
        self.assertNotIn("const z=-5.0+(col%10)*1.05", page)
        self.assertIn("NOT YET RENDERER + VISUALIZE", page)

    def test_pages_build_generates_the_layout_before_upload(self):
        workflow = (ROOT / ".github" / "workflows" / "pages.yml").read_text(encoding="utf-8")
        self.assertIn("scripts/generate_surps_walkable_shop_layout.py", workflow)
        self.assertIn("tests/python/test_walkable_shop_layout.py", workflow)
        self.assertIn("Generate the revision-pinned walkable shop scene layout", workflow)


if __name__ == "__main__":
    unittest.main()
