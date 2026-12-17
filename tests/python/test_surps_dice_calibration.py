from __future__ import annotations

import contextlib
import io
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

    def test_wilson_intervals_are_reported_per_band_and_labeled_marginal(self):
        report = calibration.analyze_calibration(self.fixture())
        uncertainty = report["targetUncertainty"]
        self.assertEqual(uncertainty["method"], "wilson-score")
        self.assertEqual(uncertainty["confidenceLevel"], 0.95)
        self.assertIn("not simultaneous", uncertainty["interpretation"])
        miss = uncertainty["bands"]["miss"]
        self.assertEqual(miss["observedCount"], 10)
        self.assertEqual(miss["sampleCount"], 100)
        self.assertAlmostEqual(miss["observedProportion"], 0.1)
        self.assertLess(miss["lower"], 0.1)
        self.assertGreater(miss["upper"], 0.1)
        self.assertGreaterEqual(miss["lower"], 0.0)
        self.assertLessEqual(miss["upper"], 1.0)

    def test_wilson_interval_handles_zero_and_all_successes(self):
        lower_zero, upper_zero = calibration._wilson_interval(0, 20)
        lower_all, upper_all = calibration._wilson_interval(20, 20)
        self.assertEqual(lower_zero, 0.0)
        self.assertGreater(upper_zero, 0.0)
        self.assertLess(lower_all, 1.0)
        self.assertEqual(upper_all, 1.0)

    def test_best_candidate_is_reported_per_adapter_family(self):
        report = calibration.analyze_calibration(self.fixture())
        self.assertEqual(report["bestCandidateByFamily"]["d6-pool"], "d6-pool-2")
        self.assertEqual(report["bestCandidateByFamily"]["polyhedral"], "polyhedral-d8")

    def test_mapping_must_cover_each_roll_total_without_overlap(self):
        document = self.fixture()
        document["candidates"][0]["outcomeBands"][1]["minimum"] = 1
        with self.assertRaisesRegex(calibration.CalibrationInputError, "overlaps"):
            calibration.analyze_calibration(document)

    def test_open_ended_outcome_band_must_be_final_range(self):
        document = self.fixture()
        document["candidates"][0]["outcomeBands"][0]["maximum"] = None
        with self.assertRaisesRegex(calibration.CalibrationInputError, "must be the final range"):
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

    def test_target_sample_count_rejects_wilson_float_overflow(self):
        document = self.fixture()
        document["target"]["counts"] = {
            "miss": 10 ** 200,
            "glancing": 0,
            "solid": 0,
            "critical": 0,
        }
        with self.assertRaisesRegex(calibration.CalibrationInputError, "exact-integer statistical limit"):
            calibration.analyze_calibration(document)

    def test_target_sample_count_accepts_exact_float_integer_boundary(self):
        document = self.fixture()
        document["target"]["counts"] = {
            "miss": 2 ** 53,
            "glancing": 0,
            "solid": 0,
            "critical": 0,
        }
        report = calibration.analyze_calibration(document)
        self.assertEqual(report["sampleCount"], 2 ** 53)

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

    def test_candidate_enumeration_has_a_hard_resource_bound(self):
        document = self.fixture()
        document["candidates"][0]["dice"] = [6] * 9
        with self.assertRaisesRegex(calibration.CalibrationInputError, "enumeration limit"):
            calibration.analyze_calibration(document)

    def test_schema_version_rejects_boolean_alias(self):
        document = self.fixture()
        document["schemaVersion"] = True
        with self.assertRaisesRegex(calibration.CalibrationInputError, "schemaVersion 1"):
            calibration.analyze_calibration(document)

    def test_family_rejects_non_string_values_as_input_errors(self):
        document = self.fixture()
        document["candidates"][0]["family"] = []
        with self.assertRaisesRegex(calibration.CalibrationInputError, "family"):
            calibration.analyze_calibration(document)

    def test_acceptance_threshold_rejects_non_finite_values(self):
        document = self.fixture()
        document["acceptanceThreshold"] = float("nan")
        with self.assertRaisesRegex(calibration.CalibrationInputError, "finite number"):
            calibration.analyze_calibration(document)

    def test_huge_integer_acceptance_threshold_is_rejected_as_out_of_range(self):
        document = self.fixture()
        document["acceptanceThreshold"] = 10 ** 400
        with self.assertRaisesRegex(calibration.CalibrationInputError, "between 0 and 1"):
            calibration.analyze_calibration(document)

    def test_cli_rejects_duplicate_json_object_keys(self):
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory) / "duplicate.json"
            source.write_text('{"schemaVersion":1,"target":{"bands":[],"bands":[]}}', encoding="utf-8")
            with contextlib.redirect_stderr(io.StringIO()):
                self.assertEqual(calibration.main([str(source)]), 1)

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
