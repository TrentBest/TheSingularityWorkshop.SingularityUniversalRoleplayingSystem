from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = ROOT / "docs" / "game-store-fps.html"
CONTRACT = ROOT / "docs" / "game-shop-cinematic-opening.md"
AUDIT = ROOT / "docs" / "immersive-shop-capability-audit.md"
CATALOG = ROOT / "docs" / "assets" / "game-store-catalog.json"


class FirstPersonShopTests(unittest.TestCase):
    def test_first_person_page_is_a_real_webgpu_host_not_a_static_mockup(self):
        page = PAGE.read_text(encoding="utf-8")
        for token in (
            '<canvas id="scene"',
            "navigator.gpu.requestAdapter()",
            "adapter.requestDevice()",
            "createRenderPipeline",
            "requestAnimationFrame(frame)",
            "function move(dt)",
            "shop-navigation.mjs",
            "stepNavigation(navigation,dt,blocked)",
            "rotateNavigation(navigation,dx,dy)",
            "clearNavigationInput(navigation)",
            "function blocked(x,z)",
            "pointermove",
            "WASD",
            "game-store.html",
        ):
            self.assertIn(token, page)
        self.assertNotIn("three.js", page.lower())
        self.assertNotIn("unpkg.com", page.lower())
        self.assertNotIn("cdn.jsdelivr.net", page.lower())

    def test_interactive_shop_is_honest_about_shared_renderer_integration(self):
        page = PAGE.read_text(encoding="utf-8")
        audit = (ROOT / "docs" / "shop-rendering-stack-audit.md").read_text(encoding="utf-8")
        proof = (ROOT / "docs" / "catalogue-driven-shop-scene.md").read_text(encoding="utf-8")
        self.assertIn("STANDALONE WEBGPU PROTOTYPE", page)
        self.assertIn("NOT YET RENDERER + VISUALIZE", page)
        self.assertIn("shop-rendering-stack-audit.md", page)
        self.assertIn("RENDERING STACK AUDIT", page)
        self.assertIn("assets/generated/surps-catalogue-shop.svg", page)
        self.assertIn("RendererFrameAdapter", proof)
        self.assertIn("SvgVisualizerBackend", proof)
        self.assertIn("not GPU execution", proof)
        self.assertIn("companion catalogue-scene proof", audit)
        self.assertIn("not yet consume that shared pipeline", audit)
        self.assertIn("No Three.js", audit)

    def test_shelf_volumes_resolve_from_canonical_catalogue_and_book_source(self):
        page = PAGE.read_text(encoding="utf-8")
        catalogue = json.loads(CATALOG.read_text(encoding="utf-8"))
        spying = next(book for book in catalogue["books"] if book["id"] == "surps.core.spying")
        self.assertTrue(spying["sourcePath"])
        for token in (
            'fetch("assets/game-store-catalog.json")',
            'b.id==="surps.core.spying"',
            'fetch("books/core-spying.md")',
            "function currentFocus()",
            "function interact()",
            "function openBook(book)",
            "id=\"reader\"",
            'id="previous"',
            'id="next"',
        ):
            self.assertIn(token, page)
        self.assertEqual(spying["status"], "draft")

    def test_creator_desk_is_source_pinned_and_explicitly_local(self):
        page = PAGE.read_text(encoding="utf-8")
        for token in (
            'id="creator-workbench"',
            'id="draft-source"',
            'id="draft-body"',
            "function currentStation()",
            "function openCreatorDesk()",
            'sessionStorage.setItem("surps.creator-workbench.v1"',
            "function saveCreatorDraft()",
            "function exportCreatorDraft()",
            "creatorSource.id",
            "Local draft · not canonical · not published",
            "no Hermit or CreatorNetwork connection is active",
        ):
            self.assertIn(token, page)

    def test_room_shows_economy_backed_illustrative_stock_displays(self):
        page = PAGE.read_text(encoding="utf-8")
        for malformed in (
            ";\\nconst stagedBooks",
            "}};\\nconst tabletop",
            "colors.gold);\\n // Staged volumes",
            ";}\\nfunction currentTable",
            ";}\\nfunction rebuildShopGeometry",
        ):
            self.assertNotIn(malformed, page, "WebGPU module must contain real source line breaks")
        for token in (
            "Central assembly table",
            "Economy-backed miniature and terrain sets",
            "stockCatalogue.forEach",
            "stockItems.push",
            "function currentStockFocus()",
            "function stageStock()",
            "stagedStock.length>=8",
            "Economy-backed miniature and terrain sets occupy the glass display cases.",
            "Staged volumes are visible tabletop instances",
            "function currentTable()",
            "function stageBook()",
            "function rebuildShopGeometry()",
            "stagedBooks.length>=8",
            "Face the central tabletop before staging a held volume.",
        ):
            self.assertIn(token, page)

    def test_documentation_marks_webgpu_cut_as_prototype_not_authoritative_host(self):
        brief = CONTRACT.read_text(encoding="utf-8")
        self.assertNotIn("\\n", brief, "documentation must contain real line breaks, not escaped newline text")
        for token in (
            "first-person WebGPU blockout prototype implemented",
            "game-store-fps.html",
            "does not yet consume a live SURPS SceneSession snapshot",
            "not use Three.js",
            "The main `game-store.html` page remains the catalogue",
        ):
            self.assertIn(token, brief)

    def test_shop_contract_reuses_creator_painting_and_printing_domains(self):
        contract = (ROOT / "docs" / "singularity-games-shop-experience.md").read_text(encoding="utf-8")
        self.assertNotIn(chr(92) + "n", contract, "shop contract must use real line breaks")
        covers = (ROOT / "docs" / "rulebook-identity-and-covers.md").read_text(encoding="utf-8")
        self.assertIn("Creator-authored cover artwork", covers)
        self.assertIn("CreatorNetwork", covers)
        self.assertIn("repository-local `coverArtwork` input", covers)
        self.assertNotIn(chr(92) + "n", covers, "cover standard must use real line breaks")
        for token in (
            "Creator-authored artwork, painting, and asset reuse",
            "CreatorNetwork",
            "Experiences",
            "BrushDepositionObservation",
            "not a complete paint-transfer solver",
            "Visualize",
            "Renderer",
            "3D-printing capability",
            "SURPS does not implement a slicer or printer driver",
            "rights and provenance",
            "Existing creator contracts to consume",
            "Experiences/issues/75",
            "blob/development/experiences/VisualArts/PAINTER_STUDIO.md",
            "PaintingDocument",
            "PaintingPointerAdapter",
            "PaintingRasterizer",
            "deterministic CPU reference",
            "not a physical pigment solver",
            "non-VR authoring surface",
            "ContentReference",
            "MediaAssetDescriptor",
            "CreatorProjectRevision",
            "ProvenanceRecord",
            "RightsDeclaration",
            "A delivery URI is a location hint",
            "must not infer a blanket licence",
        ):
            self.assertIn(token, contract)

    def test_capability_audit_distinguishes_prototype_from_production_host(self):
        audit = AUDIT.read_text(encoding="utf-8")
        self.assertIn("first-person WebGPU blockout", audit)
        self.assertIn("local presentation state", audit)
        self.assertIn("does not submit authoritative", audit)
        self.assertIn("production Experience-host integration", audit)
        self.assertNotIn("First-person navigation, a spatial input host, or a runnable interactive shop scene", audit)


if __name__ == "__main__":
    unittest.main()
