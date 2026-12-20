from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = ROOT / "docs" / "living-codex.html"


class LivingCodexTests(unittest.TestCase):
    def test_codex_is_linked_from_the_surps_landing_page(self) -> None:
        landing = (ROOT / "docs" / "index.html").read_text(encoding="utf-8")
        self.assertIn('href="living-codex.html"', landing)
        self.assertTrue(PAGE.is_file())

    def test_codex_has_accessible_motion_and_reduced_motion_support(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("@media(prefers-reduced-motion:reduce)", page)
        self.assertRegex(page, r'<svg[^>]+role="img"')
        self.assertRegex(page, r'<title id="[^"]+">')
        self.assertRegex(page, r'<desc id="[^"]+">')

    def test_interactive_playtest_is_scoped_and_uses_the_declared_bands(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn("CORE Spying", page)
        self.assertIn("Math.random()", page)
        self.assertIn("total>=target+3", page)
        self.assertIn("total>=target-2", page)
        self.assertIn("not a universal SURPS mechanic", page)
        self.assertIn('aria-live="polite"', page)

    def test_codex_links_the_living_experience_contract(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        contract = ROOT / "docs" / "living-experience-contract.md"
        self.assertTrue(contract.is_file())
        self.assertIn('href="living-experience-contract.md"', page)
        text = contract.read_text(encoding="utf-8")
        self.assertIn("Three presentation fidelities", text)
        self.assertIn("Human-first tracking", text)
        self.assertIn("First-person Pages destination", text)
        self.assertIn("pen-and-paper", text)
        self.assertIn("never invent a damage ladder", text)

    def test_living_character_action_asset_is_accessible_and_motion_aware(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        asset = ROOT / "docs" / "assets" / "rules" / "character-strike-sequence.svg"
        self.assertTrue(asset.is_file())
        self.assertIn('src="assets/rules/character-strike-sequence.svg"', page)
        svg = asset.read_text(encoding="utf-8")
        self.assertIn("character performs a three-stage training strike", svg)
        self.assertIn("@media(prefers-reduced-motion:reduce)", svg)
        self.assertIn("transform-box:fill-box;transform-origin:center", svg)
        self.assertIn("does not calculate a hit or damage", svg)

    def test_codex_links_existing_experience_and_character_assets(self) -> None:
        page = PAGE.read_text(encoding="utf-8")
        self.assertIn('href="experiences/missing-ledger/"', page)
        self.assertIn('src="assets/character-sheets/aether.svg"', page)
        self.assertIn('src="assets/character-sheets/verdant.svg"', page)


if __name__ == "__main__":
    unittest.main()
