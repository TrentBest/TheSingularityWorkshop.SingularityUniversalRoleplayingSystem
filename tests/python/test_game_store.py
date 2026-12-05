from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = ROOT / "docs" / "game-store.html"
BACKLOG_CATALOG = ROOT / "docs" / "assets" / "game-store-catalog.json"
ECONOMY_CATALOG = ROOT / "docs" / "assets" / "economy-shop-catalog.json"
BACKLOG = ROOT / ".surps" / "rulebook-backlog.json"
ART_ROOT = ROOT / "docs" / "assets" / "game-store-art"
ECONOMY_PROVENANCE = ROOT / "docs" / "assets" / "economy-source-provenance.json"


def tags(product: dict) -> set[str]:
    return set(product.get("tags") or [])


class GameStoreTests(unittest.TestCase):
    def test_complete_master_backlog_is_composed_into_the_economy_shop(self) -> None:
        source = json.loads(BACKLOG.read_text(encoding="utf-8"))
        backlog_catalog = json.loads(BACKLOG_CATALOG.read_text(encoding="utf-8"))
        economy = json.loads(ECONOMY_CATALOG.read_text(encoding="utf-8"))
        self.assertEqual(backlog_catalog["schemaVersion"], 1)
        self.assertEqual(
            [book["id"] for book in backlog_catalog["books"]],
            [book["id"] for book in source["books"]],
        )
        self.assertEqual(economy["schema"], "urn:the-singularity-workshop:economy:creator-shop-catalog")
        self.assertEqual(economy["schemaVersion"], 1)
        self.assertEqual(economy["shop"]["name"], "SURPS Game Store")

        products = economy["shop"]["products"]
        books = [product for product in products if "surps:book" in tags(product)]
        stock = [product for product in products if "surps:stock" in tags(product)]
        self.assertEqual(len(books), len(source["books"]))
        self.assertEqual(len(stock), 8)
        self.assertEqual(len(products), len(source["books"]) + 8)

        by_book_id = {
            next(tag.split("=", 1)[1] for tag in tags(product) if tag.startswith("surps:book-id=")): product
            for product in books
        }
        self.assertEqual(set(by_book_id), {book["id"] for book in source["books"]})
        for book in source["books"]:
            product = by_book_id[book["id"]]
            self.assertEqual(product["name"], book["title"])
            self.assertEqual(product["priceCurrency"], "SCR")
            self.assertGreater(product["priceAmount"], 0)
            self.assertTrue(product["media"])
            media_path = ROOT / "docs" / product["media"][0]["uri"]
            self.assertTrue(media_path.is_file(), f"Missing generated cover for {book['id']}: {media_path}")

    def test_backlog_projection_remains_generated_from_the_single_surps_authority(self) -> None:
        generator = (ROOT / "scripts" / "generate_surps_game_store_catalog.py").read_text(encoding="utf-8")
        self.assertIn('.surps" / "rulebook-backlog.json', generator)
        self.assertIn('"docs" / "assets" / "game-store-catalog.json"', generator)
        self.assertIn("Duplicate book id", generator)

    def test_economy_owns_the_shop_catalog_serialization_and_listing_edits(self) -> None:
        project = (ROOT / "samples" / "SurpsEconomyStore" / "SurpsEconomyStore.csproj").read_text(encoding="utf-8")
        program = (ROOT / "samples" / "SurpsEconomyStore" / "Program.cs").read_text(encoding="utf-8")
        workflow = (ROOT / ".github" / "workflows" / "pages.yml").read_text(encoding="utf-8")
        self.assertIn("dependencies/Economy/src/TheSingularityWorkshop.Economy", project)
        self.assertIn("CreatorShopCatalog.Export", program)
        self.assertIn("CreatorShopCatalog.Import", program)
        self.assertIn("CreatorShopCatalogEditor.AddProduct", program)
        self.assertIn("new EconomyShop", program)
        self.assertIn("new CommerceItem", program)
        self.assertIn("new Money", program)
        self.assertIn("repository: TrentBest/TheSingularityWorkshop.Economy", workflow)
        self.assertIn("ref: development", workflow)
        self.assertIn("samples/SurpsEconomyStore/SurpsEconomyStore.csproj", workflow)
        provenance = json.loads(ECONOMY_PROVENANCE.read_text(encoding="utf-8"))
        self.assertEqual(provenance["repository"], "TrentBest/TheSingularityWorkshop.Economy")
        self.assertEqual(provenance["branch"], "development")
        self.assertRegex(provenance["commit"], r"^[0-9a-f]{40}$")

    def test_store_is_linked_from_pages_and_consumes_the_economy_catalog(self) -> None:
        landing = (ROOT / "docs" / "index.html").read_text(encoding="utf-8")
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn('href="game-store.html"', landing)
        self.assertIn('fetch("assets/economy-shop-catalog.json")', page)
        self.assertIn('id="core-shelf"', page)
        self.assertIn('id="domain-shelf"', page)
        self.assertIn('id="planned-shelf"', page)
        self.assertTrue((ART_ROOT / "store-interior.svg").is_file())
        self.assertIn("assets/economy-source-provenance.json", page)
        self.assertIn("economy-store-integration.md", page)
        self.assertIn('class="store-map" aria-label="Explore the store floor"', page)
        self.assertIn('href="#book-shelves"', page)
        self.assertIn('href="#miniature-cases"', page)
        self.assertIn('href="#adventure-table"', page)
        self.assertIn('id="book-shelves"', page)
        self.assertIn('id="miniature-cases"', page)
        self.assertIn('id="adventure-table"', page)
        self.assertIn("Keyboard accessible", page)
        self.assertNotIn("</a>\\n        <a href=", landing)
        self.assertTrue((ROOT / "docs" / "economy-store-integration.md").is_file())

    def test_virtual_checkout_and_table_serialization_remain_local_only(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("Pay with pretend credits", page)
        self.assertIn("No real payment", page)
        self.assertIn("surps.game-store.adventure.v1", page)
        self.assertIn("schemaVersion:1", page)
        self.assertIn("Export adventure JSON", page)
        self.assertIn("localStorage.setItem", page)
        self.assertIn("presentation-only", page.lower())
        self.assertNotIn("stripe.com", page.lower())
        self.assertNotIn("paypal.com", page.lower())

    def test_miniatures_and_terrain_have_original_art_and_can_populate_the_table(self) -> None:
        economy = json.loads(ECONOMY_CATALOG.read_text(encoding="utf-8"))
        stock = [product for product in economy["shop"]["products"] if "surps:stock" in tags(product)]
        self.assertEqual(len(stock), 8)
        for product in stock:
            self.assertTrue(product["media"])
            self.assertTrue((ROOT / "docs" / product["media"][0]["uri"]).is_file())

        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("placeMini", page)
        self.assertIn("renderTable", page)
        self.assertIn("miniatures:placed.map", page)
        self.assertIn("not yet a shared campaign server", page)
        self.assertIn("physical miniatures, dice, and notes", page)


if __name__ == "__main__":
    unittest.main()
