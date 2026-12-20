from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / ".surps" / "rulebook-backlog.json"
CATALOG = ROOT / "docs" / "assets" / "economy-shop-catalog.json"
PROVENANCE = ROOT / "docs" / "assets" / "economy-source-provenance.json"
PAGE = ROOT / "docs" / "game-store-fps.html"
PROJECT = ROOT / "samples" / "SurpsEconomyStore" / "SurpsEconomyStore.csproj"


class EconomyStoreProjectionTests(unittest.TestCase):
    def test_generated_economy_catalog_matches_every_canonical_book(self):
        backlog = json.loads(BACKLOG.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        self.assertEqual(catalog["schema"], "urn:the-singularity-workshop:economy:creator-shop-catalog")
        self.assertEqual(catalog["schemaVersion"], 1)
        products = catalog["shop"]["products"]
        tagged = {
            next(tag.split("=", 1)[1] for tag in product["tags"] if tag.startswith("surps:book-id=")): product
            for product in products if "surps:book" in product["tags"]
        }
        self.assertEqual(set(tagged), {book["id"] for book in backlog["books"]})
        self.assertEqual(len(products), len(backlog["books"]) + 8)
        self.assertEqual(len(tagged), len(backlog["books"]))
        stock = {
            next(tag.split("=", 1)[1] for tag in product["tags"] if tag.startswith("surps:stock-id=")): product
            for product in products if "surps:stock" in product["tags"]
        }
        expected_stock = {
            "mini-party", "mini-goblin", "mini-dragon", "mini-skeletons",
            "terrain-dungeon", "terrain-ruins", "terrain-forest", "terrain-dice",
        }
        self.assertEqual(set(stock), expected_stock)
        for stock_id, product in stock.items():
            self.assertEqual(product["priceCurrency"], "SCR")
            self.assertIn("surps:stock", product["tags"])
            self.assertIn("surps:experience-stock", product["tags"])
            self.assertIn("surps:asset-fidelity=illustrative", product["tags"])
            self.assertEqual(product["kind"], 2)  # CommerceProductKind.Digital
            self.assertTrue(any(tag.startswith("surps:stock-kind=") for tag in product["tags"]))
            self.assertEqual(len(product["media"]), 1)
            self.assertTrue(product["media"][0]["uri"].endswith(f"/{stock_id}.svg"))
            self.assertTrue((ROOT / "docs" / product["media"][0]["uri"]).is_file())
        for book in backlog["books"]:
            product = tagged[book["id"]]
            self.assertEqual(product["name"], book["title"])
            self.assertEqual(product["priceCurrency"], "SCR")
            self.assertTrue(any(tag.startswith("surps:lod=") for tag in product["tags"]))

    def test_provenance_pins_both_source_revisions_and_catalog_contract(self):
        provenance = json.loads(PROVENANCE.read_text(encoding="utf-8"))
        self.assertEqual(provenance["schemaVersion"], 1)
        self.assertRegex(provenance["surpsSourceRevision"], r"^[0-9a-f]{40}$")
        self.assertRegex(provenance["economySourceRevision"], r"^[0-9a-f]{40}$")
        self.assertEqual(provenance["economyCatalogSchemaVersion"], 1)
        self.assertEqual(provenance["productCount"], len(json.loads(BACKLOG.read_text(encoding="utf-8"))["books"]) + 8)
        self.assertEqual(provenance["bookProductCount"], len(json.loads(BACKLOG.read_text(encoding="utf-8"))["books"]))
        self.assertEqual(provenance["experienceStockProductCount"], 8)

    def test_fps_shop_uses_economy_projection_without_checkout_claims(self):
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn('fetch("assets/economy-shop-catalog.json")', page)
        self.assertIn("surps:book-id=", page)
        self.assertIn("catalogState", page)
        self.assertIn("SCR", page)
        self.assertIn("local catalogue projection", page.lower())
        self.assertIn("no checkout or transaction", page.lower())
        self.assertIn("surps:stock-id=", page)
        self.assertIn("stockItems", page)
        self.assertIn("miniature", page.lower())
        self.assertIn("illustrative", page.lower())
        self.assertNotIn("payment provider", page.lower())

    def test_sample_uses_current_root_level_economy_project(self):
        project = PROJECT.read_text(encoding="utf-8")
        self.assertIn("../../dependencies/TheSingularityWorkshop.Economy/TheSingularityWorkshop.Economy.csproj", project)
        self.assertNotIn("dependencies/Economy/src", project)


if __name__ == "__main__":
    unittest.main()
