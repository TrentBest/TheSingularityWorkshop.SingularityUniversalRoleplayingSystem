from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))
import surps_dice_calibration as calibration


class ExactDiceCalibrationTests(unittest.TestCase):
    def fixture(self):
        return json.loads((ROOT / "docs/examples/synthetic-dice-calibration.example.json").read_text(encoding="utf-8"))

    def test_exact_two_d6_pmf_and_total_variation(self):
        report = calibration.analyze_calibration(self.fixture())
        self.assertEqual(report["sourceKind"], "synthetic-test-fixture")
        self.assertEqual(report["sampleCount"], 100)
        self.assertEqual(report["bestCandidateId"], "d6-pool-2")
        best = report["candidates"][0]
        self.assertEqual(best["exactOutcomeCount"], 36)
        self.assertAlmostEqual(best["probabilities"]["miss"], 3 / 36)
        self.assertAlmostEqual(best["probabilities"]["glancing"], 7 / 36)
        self.assertAlmostEqual(best["probabilities"]["solid"], 20 / 36)
        self.assertAlmostEqual(best["probabilities"]["critical"], 6 / 36)
        self.assertAlmostEqual(best["totalVariationDistance"], 1 / 18)
        self.assertTrue(best["acceptedByConfiguredThreshold"])

    def test_best_candidate_is_reported_per_adapter_family(self):
        report = calibration.analyze_calibration(self.fixture())
        self.assertEqual(report["bestCandidateByFamily"]["d6-pool"], "d6-pool-2")
        self.assertEqual(report["bestCandidateByFamily"]["polyhedral"], "polyhedral-d8")

    def test_mapping_must_cover_each_roll_total_without_overlap(self):
        document = self.fixture()
        document["candidates"][0]["outcomeBands"][1]["minimum"] = 1
        with self.assertRaisesRegex(calibration.CalibrationInputError, "overlaps"):
            calibration.analyze_calibration(document)

    def test_mapping_must_include_every_target_band(self):
        document = self.fixture()
        document["candidates"][0]["outcomeBands"].pop()
        with self.assertRaisesRegex(calibration.CalibrationInputError, "every target band"):
            calibration.analyze_calibration(document)

    def test_target_counts_must_be_positive_and_match_bands(self):
        document = self.fixture()
        document["target"]["counts"]["miss"] = 0
        del document["target"]["counts"]["critical"]
        with self.assertRaisesRegex(calibration.CalibrationInputError, "exactly match"):
            calibration.analyze_calibration(document)

    def test_d6_pool_rejects_non_d6_dice(self):
        document = self.fixture()
        document["candidates"][0]["dice"] = [8]
        with self.assertRaisesRegex(calibration.CalibrationInputError, "only d6"):
            calibration.analyze_calibration(document)

    def test_polyhedral_adapter_rejects_nonstandard_sides(self):
        document = self.fixture()
        document["candidates"][2]["dice"] = [7]
        with self.assertRaisesRegex(calibration.CalibrationInputError, "standard"):
            calibration.analyze_calibration(document)

    def test_cli_writes_deterministic_json_report(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / "report.json"
            fixture = ROOT / "docs/examples/synthetic-dice-calibration.example.json"
            self.assertEqual(calibration.main([str(fixture), str(output)]), 0)
            first = output.read_text(encoding="utf-8")
            self.assertEqual(calibration.main([str(fixture), str(output)]), 0)
            self.assertEqual(output.read_text(encoding="utf-8"), first)
            self.assertEqual(json.loads(first)["bestCandidateId"], "d6-pool-2")


if __name__ == "__main__":
    unittest.main()
