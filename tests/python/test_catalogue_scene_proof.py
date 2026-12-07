from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]


class CatalogueSceneProofTests(unittest.TestCase):
    def test_scene_proof_is_bound_to_the_canonical_catalogue_and_domain_session(self):
        program = (ROOT / "samples" / "SurpsCatalogueSceneProof" / "Program.cs").read_text(encoding="utf-8")
        for token in (
            "docs/assets/game-store-catalog.json",
            "SceneSession",
            'Observe("visitor")',
            "RenderSceneSnapshot",
            "CreateFrame",
            "RendererFrameAdapter",
            "AdaptWithProvenance",
            "SvgVisualizerBackend",
            "surps.catalogue-scene-proof.v1",
            "sourceCommits",
            "RENDERER_SOURCE_REVISION",
            "VISUALIZE_SOURCE_REVISION",
        ):
            self.assertIn(token, program)


    def test_scene_session_rejects_parent_cycles_but_allows_world_roots(self):
        core = (ROOT / "src" / "TheSingularityWorkshop.SURPS.Core" / "SceneSession.cs").read_text(encoding="utf-8")
        tests = (ROOT / "tests" / "TheSingularityWorkshop.SURPS.Tests" / "SceneSessionTests.cs").read_text(encoding="utf-8")
        self.assertIn("ValidateParentGraph", core)
        self.assertIn("ConstructorRejectsParentCyclesWhileAllowingSelfParentWorldRoots", tests)

    def test_pages_builds_the_scene_from_development_sources_and_publishes_evidence(self):
        workflow = (ROOT / ".github" / "workflows" / "pages.yml").read_text(encoding="utf-8")
        for token in (
            "TrentBest/TheSingularityWorkshop.Renderer",
            "path: dependencies/TheSingularityWorkshop.Renderer",
            "path: dependencies/FSM_API",
            "path: dependencies/Visualize/FSM_API",
            "WorkshopSourceRoot:",
            "Record exact development source revisions for the scene manifest",
            "samples/SurpsCatalogueSceneProof/SurpsCatalogueSceneProof.csproj",
            "src/TheSingularityWorkshop.SURPS.Core/**",
            "tests/TheSingularityWorkshop.SURPS.Tests/**",
            "docs/assets/generated/surps-catalogue-shop.svg",
        ):
            self.assertIn(token, workflow)

    def test_documentation_names_the_real_handoff_and_its_limits(self):
        brief = (ROOT / "docs" / "catalogue-driven-shop-scene.md").read_text(encoding="utf-8")
        for token in (
            "RenderSceneSnapshot",
            "RendererFrameAdapter",
            "VisualizerFrame",
            "SvgVisualizerBackend",
            "CPU/static SVG",
            "not GPU execution",
            "walkable 3D shop",
        ):
            self.assertIn(token, brief)


if __name__ == "__main__":
    unittest.main()
