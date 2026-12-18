from __future__ import annotations
import json
import re
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
PAGE=ROOT/"docs"/"game-store.html"
CATALOG=ROOT/"docs"/"assets"/"game-store-catalog.json"
ART=ROOT/"docs"/"assets"/"game-store-art"/"store-interior.svg"
class GameShopTests(unittest.TestCase):
    def test_catalogue_is_a_unique_projection_of_the_master_backlog(self):
        source=json.loads((ROOT/".surps"/"rulebook-backlog.json").read_text(encoding="utf-8"))
        catalog=json.loads(CATALOG.read_text(encoding="utf-8"))
        self.assertEqual(catalog["schemaVersion"],1)
        self.assertEqual([x["id"] for x in catalog["books"]],[x["id"] for x in source["books"]])
        self.assertEqual(len({x["id"] for x in catalog["books"]}),len(catalog["books"]))
    def test_catalogue_filters_cover_every_declared_category(self):
        catalog=json.loads(CATALOG.read_text(encoding="utf-8"))
        categories={book["category"] for book in catalog["books"] if book.get("category")}
        page=PAGE.read_text(encoding="utf-8")
        self.assertGreater(len(categories),5)
        self.assertIn("function renderFilters()",page)
        self.assertIn("new Set(catalogue.map(b=>b.category)",page)
        self.assertIn('id="catalog-filters"',page)
        self.assertNotIn('data-filter="Campaign"',page)

    def test_local_draft_storage_errors_and_restore_use_canonical_catalogue(self):
        page=PAGE.read_text(encoding="utf-8")
        self.assertIn("Could not save this draft in this browser",page)
        self.assertIn("could not restore this draft",page.lower())
        self.assertIn("s.selectedBooks.map(entry=>",page)
        self.assertIn("catalogue.find(x=>x.id===entry.id)",page)
        self.assertNotIn("selected=s.selectedBooks",page)

    def test_json_export_defers_object_url_release_and_reports_failures(self):
        page=PAGE.read_text(encoding="utf-8")
        self.assertIn("window.setTimeout(()=>URL.revokeObjectURL(url),1000)",page)
        self.assertIn("Could not export this draft",page)
        self.assertIn("JSON export requested. Check your browser downloads.",page)
        self.assertIn("a.hidden=true;document.body.appendChild(a);a.click();a.remove()",page)

    def test_shop_documentation_matches_dynamic_catalogue_and_local_draft(self):
        brief=(ROOT/"docs"/"game-shop-cinematic-opening.md").read_text(encoding="utf-8")
        for token in ("category controls are generated", "not a shared campaign service", "export it as JSON"):
            self.assertIn(token,brief)

    def test_workshop_handoff_documents_real_capabilities_and_limits(self):
        brief=(ROOT/"docs"/"game-shop-cinematic-opening.md").read_text(encoding="utf-8")
        for token in ("RenderSceneSnapshot", "RendererFrameAdapter.Adapt", "VisualizerFrame", "VisualizerResourceCatalog", "SvgVisualizerBackend", "creator-network.channel/1", "loopback-only", "not a renderer scene graph", "storybuilder.authored-scene-beat.v1", "shop-specific place/scene/beat assignment and exported snapshot are still pending", "not a claim that SURPS currently references Renderer/Visualize"):
            self.assertIn(token,brief)

    def test_shop_has_tabletop_and_local_draft_without_fake_checkout(self):
        page=PAGE.read_text(encoding="utf-8")
        for token in ("data-filter","Bring to table","SURPS.TabletopDraft","localStorage","Export JSON","Economy remains the authority"):
            self.assertIn(token,page)
        self.assertNotRegex(page,re.compile(r"card number|CVV|payment form|payment provider",re.I))
        self.assertTrue(ART.is_file())
    def test_cinematic_opening_is_skippable_and_honest_about_its_medium(self):
        page=(ROOT/"docs"/"game-store-opening.html").read_text(encoding="utf-8")
        for token in ("The Adventure", "animation-duration:24s", "prefers-reduced-motion:reduce", "Replay opening", "Enter the shop", "Skip intro", "store-interior.svg", "Silent by design", "illustrated 2D opening"):
            self.assertIn(token,page)
        self.assertIn("href=\"game-store-opening.html\"", (ROOT/"docs"/"game-store.html").read_text(encoding="utf-8"))
        self.assertIn("href=\"game-store-opening.html\"", (ROOT/"docs"/"index.html").read_text(encoding="utf-8"))
        self.assertIn(".copy{position:relative",page)
        self.assertIn(".final-title{opacity:1;transform:none}",page)
        brief=(ROOT/"docs"/"game-shop-cinematic-opening.md").read_text(encoding="utf-8")
        self.assertIn("first 2D browser cut implemented",brief)
        self.assertIn("Opening sequence — implemented 24-second 2D cut",brief)
        self.assertIn("**Yes — the first cut now exists",brief)
        self.assertNotIn("**Not yet.**",brief)
        self.assertNotRegex(page,re.compile(r"<audio|autoplay|<video",re.I))


    def test_calibration_exhibit_is_provenance_bound_and_honest_about_pending_samples(self):
        page=PAGE.read_text(encoding="utf-8")
        study=json.loads((ROOT/"docs"/"examples"/"archery-calibration-study.example.json").read_text(encoding="utf-8"))
        schema=json.loads((ROOT/"schemas"/"calibration-study.schema.json").read_text(encoding="utf-8"))
        contract=(ROOT/"docs"/"calibration-pipeline.md").read_text(encoding="utf-8")
        self.assertIn('id="calibration-title"',page)
        self.assertIn("Contract established · sampling pending",page)
        self.assertIn("does not display measured archery data",page)
        self.assertIn("currently lacks the aim/release variation channels",page)
        self.assertIn('href="calibration-pipeline.md"',page)
        self.assertEqual(study["status"],"planned")
        self.assertEqual(study["sampling"]["sampleCount"],0)
        self.assertNotIn("outcomes",study)
        self.assertNotIn("diceAdapters",study)
        self.assertEqual(schema["$schema"],"https://json-schema.org/draft/2020-12/schema")
        for token in ("Gestures", "Physics", "SURPS", "total variation distance", "D6", "polyhedral", "speed and root lateral-offset channels only", "proposed interoperability envelope"):
            self.assertIn(token,contract)
        self.assertIn("not measured simulation output", study["limitations"][0])

    def test_shop_art_is_accessibly_described(self):
        art=ART.read_text(encoding="utf-8")
        self.assertIn("<title",art)
        self.assertIn("<desc",art)
    def test_index_experience_links_have_no_literal_escape_artifacts(self):
        page=(ROOT/"docs"/"index.html").read_text(encoding="utf-8")
        self.assertNotIn(r"\n",page)
        self.assertIn('href="game-store-opening.html"',page)
        self.assertIn('href="game-store.html"',page)

    def test_shop_cinematic_tracks_published_storybuilder_contract_without_inventing_ids(self):
        brief=(ROOT/"docs"/"game-shop-cinematic-opening.md").read_text(encoding="utf-8")
        for token in ("AUTHORED_SCENE_BEAT_CONTRACT.md", "storybuilder.authored-scene-beat.v1", "deterministic exporter", "canonical shop destination/place/scene/revision IDs", "exact exported shop manifest snapshot/digest", "not a renderer scene graph"):
            self.assertIn(token,brief)
        self.assertIn("StoryBuilder has moved beyond the earlier proposed-only state",brief)
        self.assertNotIn("The proposed declaration is not yet a finalized importable scene schema",brief)

    def test_singularity_games_shop_vision_is_linked_and_truthful(self):
        contract=(ROOT/"docs"/"singularity-games-shop-experience.md").read_text(encoding="utf-8")
        for token in ("first-person view positioned just inside the shop entrance", "Digital miniatures", "Terrain kits", "Optional 3D-printing capability", "MyVR", "MyVR issue [#42]", "MyVR issue #48", "submits zero projection layers", "Workshop Moniker", "digital worlds", "does not change those maturity claims"):
            self.assertIn(token,contract)
        page=PAGE.read_text(encoding="utf-8")
        self.assertIn("Singularity Games Shop",page)
        self.assertIn("optional where asset rights permit",page)
        self.assertIn('href="singularity-games-shop-experience.md"',page)
        brief=(ROOT/"docs"/"game-shop-cinematic-opening.md").read_text(encoding="utf-8")
        self.assertIn("Destination beyond the current 2D cut",brief)
        self.assertIn("MyVR as an intended host target",brief)
        self.assertIn("MyVR issue #48",brief)
        self.assertIn("never presented as manufacturing or fulfillment",brief)

    def test_shop_exposes_honest_hermit_quest_adventure_campaign_path(self):
        page=PAGE.read_text(encoding="utf-8")
        contract=(ROOT/"docs"/"singularity-games-shop-experience.md").read_text(encoding="utf-8")
        for token in ("The Adventure Forge", "01 · Quest", "02 · Adventure", "03 · Campaign",
                      "Authoring lane · in progress", "not a live Hermit integration",
                      "TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/21"):
            self.assertIn(token,page)
        for token in ("Hermit-assisted content creation", "draft → preview → revise → submit for owner acceptance",
                      "StoryBuilder", "Gauntlet", "CreatorNetwork",
                      "generated draft", "must label it as in progress"):
            self.assertIn(token,contract)
        self.assertIn("The Adventure Forge", page)
        self.assertNotIn("Hermit has published a campaign", page)


    def test_adventure_forge_quest_packet_is_source_grounded_and_unaccepted(self):
        page=PAGE.read_text(encoding="utf-8")
        packet=(ROOT/"docs"/"quest-authoring"/"missing-ledger-draft.md").read_text(encoding="utf-8")
        graph=json.loads((ROOT/"experiences"/"missing-ledger"/"story-graph.json").read_text(encoding="utf-8"))
        books=json.loads((ROOT/"experiences"/"missing-ledger"/"experience-books.json").read_text(encoding="utf-8"))
        microbundle=json.loads((ROOT/".surps"/"microbundles"/"core-spying.microbundle.json").read_text(encoding="utf-8"))
        self.assertIn('href="quest-authoring/missing-ledger-draft.md"',page)
        self.assertIn("not a Hermit-generated artifact",packet)
        self.assertIn("Canonical StoryBuilder identity: **unassigned**",packet)
        self.assertIn("Owner acceptance: **not requested or recorded**",packet)
        self.assertIn("No referee secrets are included in this public repository packet",packet)
        self.assertIn("completion, failure, and withdrawal",packet.lower())
        self.assertEqual(books["books"][0]["id"],"surps.core.spying")
        self.assertEqual(microbundle["id"],"surps.microbundle.core.spying")
        self.assertEqual(microbundle["version"],"0.1.0")
        self.assertEqual(graph["experienceId"],books["experience"]["id"])
        self.assertTrue(any(c.get("outcomeBranches") for n in graph["nodes"] for c in n["choices"]))
        self.assertIn("surps.core.spying.resolution.outcome-bands",packet)
        self.assertIn("awaiting StoryBuilder assignment",packet)

if __name__=="__main__":unittest.main()
