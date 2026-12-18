from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
from scripts.validate_surps_pages_links import validate


class SurpsPagesLinkValidatorTests(unittest.TestCase):
    def test_valid_local_routes_assets_and_html_anchors_pass(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "index.html").write_text(
                '<a href="guide.html#rules">Guide</a><img src="assets/shop.svg">',
                encoding="utf-8",
            )
            (root / "guide.html").write_text('<h2 id="rules">Rules</h2>', encoding="utf-8")
            (root / "assets").mkdir()
            (root / "assets" / "shop.svg").write_text("<svg/>", encoding="utf-8")
            self.assertEqual(validate(root), [])

    def test_markdown_source_satisfies_its_github_pages_html_route(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "index.html").write_text(
                '<a href="architecture.html">Architecture</a>'
                '<a href="Theory/tabletop-campaign-composition.html">Campaign</a>',
                encoding="utf-8",
            )
            (root / "architecture.md").write_text("# Architecture", encoding="utf-8")
            theory = root / "Theory"
            theory.mkdir()
            (theory / "tabletop-campaign-composition.md").write_text("# Campaign", encoding="utf-8")
            self.assertEqual(validate(root), [])

    def test_missing_targets_and_anchors_are_reported(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "index.html").write_text(
                '<a href="missing.html">Missing</a><a href="#absent">Anchor</a>',
                encoding="utf-8",
            )
            errors = validate(root)
            self.assertEqual(len(errors), 2)
            self.assertTrue(any("missing local href" in error for error in errors))
            self.assertTrue(any("missing anchor #absent" in error for error in errors))

    def test_markdown_directory_indexes_are_valid_local_destinations(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "index.html").write_text('<a href="books/">Books</a>', encoding="utf-8")
            (root / "books").mkdir()
            (root / "books" / "index.md").write_text("# Books", encoding="utf-8")
            self.assertEqual(validate(root), [])

    def test_parent_traversal_is_rejected(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory) / "site"
            root.mkdir()
            (root / "index.html").write_text('<a href="../outside.html">Escape</a>', encoding="utf-8")
            errors = validate(root)
            self.assertEqual(len(errors), 1)
            self.assertIn("escapes site root", errors[0])


if __name__ == "__main__":
    unittest.main()
