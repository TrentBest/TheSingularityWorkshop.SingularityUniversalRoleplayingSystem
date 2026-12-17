from __future__ import annotations

import contextlib
import copy
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))
import surps_physics_projectile_ingest as ingestion


class PhysicsProjectileIngestionTests(unittest.TestCase):
    def vector(self, x, y, z):
        return {"x": x, "y": y, "z": z}

    def run_record(self, run_id, speed=10.0):
        return {
            "modelId": "kinematics.constant-acceleration-projectile",
            "modelVersion": "1",
            "schemaVersion": 1,
            "coordinateConvention": "Right-handed, z-up; azimuth in x-y plane.",
            "units": {
                "acceleration": "m/s^2",
                "angle": "degree",
                "position": "m",
                "speed": "m/s",
                "time": "s",
                "velocity": "m/s",
            },
            "definition": {
                "runId": run_id,
                "initialPosition": self.vector(0, 0, 0),
                "launchSpeed": speed,
                "elevationDegrees": 0,
                "azimuthDegrees": 0,
                "gravity": self.vector(0, 0, -9.81),
                "deltaTime": 0.5,
                "stepCount": 2,
            },
            "samples": [
                {"position": self.vector(0, 0, 0), "velocity": self.vector(speed, 0, 0), "elapsedTime": 0},
                {"position": self.vector(speed * 0.5, 0, -1.22625), "velocity": self.vector(speed, 0, -4.905), "elapsedTime": 0.5},
                {"position": self.vector(speed, 0, -4.905), "velocity": self.vector(speed, 0, -9.81), "elapsedTime": 1.0},
            ],
            "completedSteps": 2,
        }

    def trial(self, run_id, hit, speed=10.0):
        impact_time = 4.0 / speed
        impact_vertical_velocity = -9.81 * impact_time
        impact_position = self.vector(4.0, 0, -4.905 * impact_time * impact_time)
        impact_velocity = self.vector(speed, 0, impact_vertical_velocity)
        energy = 0.5 * 0.2 * (speed * speed + impact_vertical_velocity * impact_vertical_velocity)
        state = {
            "position": copy.deepcopy(impact_position),
            "velocity": copy.deepcopy(impact_velocity),
            "elapsedTime": impact_time,
        } if hit else None
        intersection = {
            "modelId": "collision.constant-acceleration-point-vs-aabb",
            "modelVersion": "1",
            "runId": run_id,
            "targetId": "test-target",
            "hit": hit,
            "intersectionState": state,
        }
        diagnostic = None
        if hit:
            diagnostic = {
                "modelId": "collision.projectile-impact-diagnostics",
                "modelVersion": "1",
                "runId": run_id,
                "targetId": "test-target",
                "timeSeconds": impact_time,
                "positionMetres": copy.deepcopy(impact_position),
                "velocityMetresPerSecond": copy.deepcopy(impact_velocity),
                "massKilograms": 0.2,
                "momentumKilogramMetresPerSecond": self.vector(0.2 * speed, 0, 0.2 * impact_vertical_velocity),
                "kineticEnergyJoules": energy,
            }
        return {"runRecord": self.run_record(run_id, speed), "intersection": intersection, "impactDiagnostics": diagnostic}

    def fixture(self):
        return {
            "schemaVersion": 1,
            "studyId": "synthetic-projectile-ingestion-test",
            "physicsSourceRevision": "a" * 40,
            "target": {
                "id": "test-target",
                "boundsMetres": {
                    "minimum": self.vector(4, -1, -2),
                    "maximum": self.vector(4.5, 1, 1),
                },
                "coordinateConvention": "Right-handed, z-up",
            },
            "classification": {
                "missBandId": "miss",
                "hitEnergyBands": [
                    {"bandId": "low", "minimumJoules": 0, "maximumJoules": 20},
                    {"bandId": "high", "minimumJoules": 20, "maximumJoules": None},
                ],
            },
            "trials": [
                self.trial("run-miss", False),
                self.trial("run-low", True, speed=10.0),
                self.trial("run-high", True, speed=20.0),
            ],
        }

    def test_aggregates_physics_owned_miss_and_energy_band_counts(self):
        report = ingestion.ingest_projectile_records(self.fixture())
        self.assertEqual(report["sourceKind"], "physics-projectile-ingestion")
        self.assertEqual(report["sampleCount"], 3)
        self.assertEqual(report["target"]["bands"], ["miss", "low", "high"])
        self.assertEqual(report["target"]["counts"], {"miss": 1, "low": 1, "high": 1})
        self.assertEqual(report["sourceRuns"][2]["outcomeBandId"], "high")
        self.assertEqual(len(report["sourceRuns"][1]["sourceRecordSha256"]), 64)

    def test_rejects_run_identity_mismatch(self):
        document = self.fixture()
        document["trials"][1]["intersection"]["runId"] = "different-run"
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "intersection runId"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_impact_diagnostics_that_disagree_with_intersection(self):
        document = self.fixture()
        document["trials"][1]["impactDiagnostics"]["positionMetres"]["x"] = 99
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "do not match intersection"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_duplicate_run_ids(self):
        document = self.fixture()
        document["trials"][2] = copy.deepcopy(document["trials"][1])
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "duplicate Physics runId"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_boolean_aliases_for_schema_and_step_versions(self):
        document = self.fixture()
        document["schemaVersion"] = True
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "schemaVersion 1"):
            ingestion.ingest_projectile_records(document)

        document = self.fixture()
        document["trials"][0]["runRecord"]["schemaVersion"] = True
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "schemaVersion 1"):
            ingestion.ingest_projectile_records(document)

        document = self.fixture()
        document["trials"][0]["runRecord"]["completedSteps"] = True
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "completedSteps"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_unrepresentable_integer_measurements_as_input_errors(self):
        document = self.fixture()
        document["target"]["boundsMetres"]["minimum"]["x"] = 10 ** 400
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "must be a finite number"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_non_si_units_and_inconsistent_sample_count(self):
        document = self.fixture()
        document["trials"][0]["runRecord"]["units"]["position"] = "ft"
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "unit position"):
            ingestion.ingest_projectile_records(document)
        document = self.fixture()
        document["trials"][0]["runRecord"]["completedSteps"] = 1
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "completedSteps"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_unmapped_or_overlapping_energy_bands(self):
        document = self.fixture()
        document["classification"]["hitEnergyBands"][1]["minimumJoules"] = 9
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "contiguous"):
            ingestion.ingest_projectile_records(document)

    def test_rejects_hit_without_physics_diagnostics(self):
        document = self.fixture()
        document["trials"][1]["impactDiagnostics"] = None
        with self.assertRaisesRegex(ingestion.ProjectileIngestionError, "impactDiagnostics"):
            ingestion.ingest_projectile_records(document)

    def test_cli_rejects_duplicate_json_object_keys(self):
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory) / "duplicate.json"
            source.write_text('{"schemaVersion":1,"target":{"id":"first","id":"second"}}', encoding="utf-8")
            with contextlib.redirect_stderr(io.StringIO()):
                self.assertEqual(ingestion.main([str(source)]), 1)

    def test_cli_writes_deterministic_json(self):
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory) / "input.json"
            output = Path(directory) / "output.json"
            source.write_text(json.dumps(self.fixture()), encoding="utf-8")
            self.assertEqual(ingestion.main([str(source), str(output)]), 0)
            first = output.read_text(encoding="utf-8")
            self.assertEqual(ingestion.main([str(source), str(output)]), 0)
            self.assertEqual(output.read_text(encoding="utf-8"), first)


if __name__ == "__main__":
    unittest.main()
