"""Regression tests for SURPS sourcebook catalogue file loading."""
from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "scripts"))
import validate_surps_catalog as catalog


class CatalogueFileLoadingTests(unittest.TestCase):
    def test_missing_json_file_is_reported_without_crashing(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            missing = root / "books" / "missing.book.json"
            errors: list[str] = []
            with patch.object(catalog, "ROOT", root):
                result = catalog.load_json(missing, errors)

        self.assertIsNone(result)
        self.assertEqual(["Missing file: books/missing.book.json"], errors)

    def test_malformed_json_is_reported_without_crashing(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            malformed = root / "broken.json"
            malformed.write_text("{not json", encoding="utf-8")
            errors: list[str] = []
            with patch.object(catalog, "ROOT", root):
                result = catalog.load_json(malformed, errors)

        self.assertIsNone(result)
        self.assertEqual(1, len(errors))
        self.assertIn("Cannot read JSON broken.json", errors[0])

    def test_non_object_json_is_rejected(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            document = root / "array.json"
            document.write_text("[]", encoding="utf-8")
            errors: list[str] = []
            with patch.object(catalog, "ROOT", root):
                result = catalog.load_json(document, errors)

        self.assertIsNone(result)
        self.assertEqual(["Expected a JSON object: array.json"], errors)


if __name__ == "__main__":
    unittest.main()
