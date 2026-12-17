#!/usr/bin/env python3
"""Validate and aggregate source-pinned Physics projectile impact records for SURPS.

This adapter consumes Physics-owned JSON outputs. It never simulates a trajectory,
recomputes an intersection, or derives physical impact quantities itself.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import re
import sys
from pathlib import Path
from typing import Any


class ProjectileIngestionError(ValueError):
    """Raised when a supplied Physics record set cannot be safely reconciled."""


def _reject_duplicate_json_keys(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    """Reject duplicate object members instead of silently accepting the last value."""
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise ProjectileIngestionError(f"duplicate JSON object key: {key}")
        result[key] = value
    return result


RUN_MODEL = "kinematics.constant-acceleration-projectile"
INTERSECTION_MODEL = "collision.constant-acceleration-point-vs-aabb"
IMPACT_MODEL = "collision.projectile-impact-diagnostics"
REQUIRED_UNITS = {
    "position": "m",
    "velocity": "m/s",
    "acceleration": "m/s^2",
    "time": "s",
}


def _object(value: Any, label: str) -> dict[str, Any]:
    if not isinstance(value, dict):
        raise ProjectileIngestionError(f"{label} must be an object")
    return value


def _text(value: Any, label: str) -> str:
    if not isinstance(value, str) or not value.strip():
        raise ProjectileIngestionError(f"{label} must be a non-empty string")
    return value


def _number(value: Any, label: str, minimum: float | None = None) -> float:
    if (isinstance(value, bool) or not isinstance(value, (int, float))
            or (isinstance(value, float) and not math.isfinite(value))):
        raise ProjectileIngestionError(f"{label} must be a finite number")
    try:
        result = float(value)
    except OverflowError as exc:
        raise ProjectileIngestionError(f"{label} must be a finite number") from exc
    if not math.isfinite(result):
        raise ProjectileIngestionError(f"{label} must be a finite number")
    if minimum is not None and result < minimum:
        raise ProjectileIngestionError(f"{label} must be at least {minimum}")
    return result


def _vector(value: Any, label: str) -> dict[str, float]:
    vector = _object(value, label)
    return {axis: _number(vector.get(axis), f"{label}.{axis}") for axis in ("x", "y", "z")}


def _close(left: float, right: float) -> bool:
    return math.isclose(left, right, rel_tol=1e-9, abs_tol=1e-9)


def _validate_target(target_value: Any) -> tuple[dict[str, Any], str]:
    target = _object(target_value, "target")
    target_id = _text(target.get("id"), "target.id")
    bounds = _object(target.get("boundsMetres"), "target.boundsMetres")
    minimum = _vector(bounds.get("minimum"), "target.boundsMetres.minimum")
    maximum = _vector(bounds.get("maximum"), "target.boundsMetres.maximum")
    for axis in ("x", "y", "z"):
        if minimum[axis] > maximum[axis]:
            raise ProjectileIngestionError(f"target bounds minimum.{axis} exceeds maximum.{axis}")
    convention = _text(target.get("coordinateConvention"), "target.coordinateConvention").lower()
    if "right-handed" not in convention or "z-up" not in convention:
        raise ProjectileIngestionError("target coordinate convention must declare right-handed, z-up coordinates")
    return {
        "id": target_id,
        "boundsMetres": {"minimum": minimum, "maximum": maximum},
        "coordinateConvention": target.get("coordinateConvention"),
    }, target_id


def _validate_classification(value: Any) -> tuple[str, list[dict[str, Any]], list[str]]:
    policy = _object(value, "classification")
    miss_band = _text(policy.get("missBandId"), "classification.missBandId")
    raw_bands = policy.get("hitEnergyBands")
    if not isinstance(raw_bands, list) or not raw_bands:
        raise ProjectileIngestionError("classification.hitEnergyBands must be a non-empty array")

    bands: list[dict[str, Any]] = []
    ids = {miss_band}
    cursor = 0.0
    terminal = False
    for index, raw in enumerate(raw_bands):
        item = _object(raw, f"classification.hitEnergyBands[{index}]")
        band_id = _text(item.get("bandId"), f"classification.hitEnergyBands[{index}].bandId")
        if band_id in ids:
            raise ProjectileIngestionError(f"duplicate outcome band id: {band_id}")
        ids.add(band_id)
        lower = _number(item.get("minimumJoules"), f"classification.hitEnergyBands[{index}].minimumJoules", 0)
        upper_value = item.get("maximumJoules")
        upper = None if upper_value is None else _number(
            upper_value, f"classification.hitEnergyBands[{index}].maximumJoules", 0
        )
        if terminal:
            raise ProjectileIngestionError("no hit-energy band may follow an unbounded band")
        if not _close(lower, cursor):
            raise ProjectileIngestionError("hit-energy bands must be contiguous, starting at 0 joules")
        if upper is not None and upper <= lower:
            raise ProjectileIngestionError(f"hit-energy band {band_id} must have maximum greater than minimum")
        bands.append({"bandId": band_id, "minimumJoules": lower, "maximumJoules": upper})
        if upper is None:
            terminal = True
        else:
            cursor = upper
    if not terminal:
        raise ProjectileIngestionError("the final hit-energy band must have maximumJoules null")
    return miss_band, bands, [miss_band, *(item["bandId"] for item in bands)]


def _validate_run_record(value: Any) -> tuple[dict[str, Any], str]:
    record = _object(value, "trial.runRecord")
    if record.get("modelId") != RUN_MODEL or str(record.get("modelVersion")) != "1":
        raise ProjectileIngestionError("unsupported Physics projectile run-record model/version")
    if isinstance(record.get("schemaVersion"), bool) or record.get("schemaVersion") != 1:
        raise ProjectileIngestionError("Physics projectile run record must use schemaVersion 1")
    units = _object(record.get("units"), "trial.runRecord.units")
    for key, unit in REQUIRED_UNITS.items():
        if units.get(key) != unit:
            raise ProjectileIngestionError(f"Physics run-record unit {key} must be {unit}")
    convention = _text(record.get("coordinateConvention"), "trial.runRecord.coordinateConvention").lower()
    if "right-handed" not in convention or "z-up" not in convention:
        raise ProjectileIngestionError("Physics run record must declare right-handed, z-up coordinates")

    definition = _object(record.get("definition"), "trial.runRecord.definition")
    run_id = _text(definition.get("runId"), "trial.runRecord.definition.runId")
    step_count = definition.get("stepCount")
    if isinstance(step_count, bool) or not isinstance(step_count, int) or step_count < 1:
        raise ProjectileIngestionError("Physics run-record definition.stepCount must be a positive integer")
    _vector(definition.get("initialPosition"), "trial.runRecord.definition.initialPosition")
    _vector(definition.get("gravity"), "trial.runRecord.definition.gravity")
    _number(definition.get("launchSpeed"), "trial.runRecord.definition.launchSpeed", 0)
    _number(definition.get("elevationDegrees"), "trial.runRecord.definition.elevationDegrees")
    _number(definition.get("azimuthDegrees"), "trial.runRecord.definition.azimuthDegrees")
    delta_time = _number(definition.get("deltaTime"), "trial.runRecord.definition.deltaTime", 0)
    if delta_time <= 0:
        raise ProjectileIngestionError("Physics run-record definition.deltaTime must be positive")
    samples = record.get("samples")
    if not isinstance(samples, list) or len(samples) != step_count + 1:
        raise ProjectileIngestionError("Physics run-record samples must contain the initial state plus every declared step")
    completed_steps = record.get("completedSteps")
    if isinstance(completed_steps, bool) or completed_steps != step_count:
        raise ProjectileIngestionError("Physics run-record completedSteps does not match its definition")
    previous_time = -math.inf
    for index, raw_sample in enumerate(samples):
        sample = _object(raw_sample, f"trial.runRecord.samples[{index}]")
        elapsed = _number(sample.get("elapsedTime"), f"trial.runRecord.samples[{index}].elapsedTime", 0)
        _vector(sample.get("position"), f"trial.runRecord.samples[{index}].position")
        _vector(sample.get("velocity"), f"trial.runRecord.samples[{index}].velocity")
        if elapsed <= previous_time:
            raise ProjectileIngestionError("Physics projectile sample times must be strictly increasing")
        if not _close(elapsed, index * delta_time):
            raise ProjectileIngestionError("Physics projectile sample time does not match its logical step")
        previous_time = elapsed
    if not _close(previous_time, step_count * delta_time):
        raise ProjectileIngestionError("Physics final sample time does not match stepCount * deltaTime")
    return record, run_id


def _validate_trial(trial_value: Any, target_id: str, target_bounds: dict[str, Any]) -> dict[str, Any]:
    trial = _object(trial_value, "trial")
    run_record, run_id = _validate_run_record(trial.get("runRecord"))
    intersection = _object(trial.get("intersection"), "trial.intersection")
    if intersection.get("modelId") != INTERSECTION_MODEL or str(intersection.get("modelVersion")) != "1":
        raise ProjectileIngestionError(f"run {run_id}: unsupported Physics intersection model/version")
    if intersection.get("runId") != run_id:
        raise ProjectileIngestionError(f"run {run_id}: intersection runId does not match Physics run record")
    if intersection.get("targetId") != target_id:
        raise ProjectileIngestionError(f"run {run_id}: intersection targetId does not match study target")
    hit = intersection.get("hit")
    if not isinstance(hit, bool):
        raise ProjectileIngestionError(f"run {run_id}: intersection.hit must be boolean")
    state = intersection.get("intersectionState")
    diagnostics = trial.get("impactDiagnostics")

    if not hit:
        if state is not None or diagnostics is not None:
            raise ProjectileIngestionError(f"run {run_id}: a miss must not carry intersection state or impact diagnostics")
        return {"runId": run_id, "targetId": target_id, "hit": False, "kineticEnergyJoules": None}

    if state is None:
        raise ProjectileIngestionError(f"run {run_id}: confirmed hit is missing intersectionState")
    state = _object(state, f"run {run_id}.intersectionState")
    elapsed = _number(state.get("elapsedTime"), f"run {run_id}.intersectionState.elapsedTime", 0)
    position = _vector(state.get("position"), f"run {run_id}.intersectionState.position")
    velocity = _vector(state.get("velocity"), f"run {run_id}.intersectionState.velocity")
    for axis in ("x", "y", "z"):
        if position[axis] < target_bounds["minimum"][axis] - 1e-9 or position[axis] > target_bounds["maximum"][axis] + 1e-9:
            raise ProjectileIngestionError(f"run {run_id}: intersection position is outside the declared target bounds")
    diagnostic = _object(diagnostics, f"run {run_id}.impactDiagnostics")
    if diagnostic.get("modelId") != IMPACT_MODEL or str(diagnostic.get("modelVersion")) != "1":
        raise ProjectileIngestionError(f"run {run_id}: unsupported Physics impact-diagnostics model/version")
    if diagnostic.get("runId") != run_id or diagnostic.get("targetId") != target_id:
        raise ProjectileIngestionError(f"run {run_id}: impact-diagnostics identity does not match intersection")
    diagnostic_time = _number(diagnostic.get("timeSeconds"), f"run {run_id}.impactDiagnostics.timeSeconds", 0)
    if diagnostic_time > run_record["samples"][-1]["elapsedTime"]:
        raise ProjectileIngestionError(f"run {run_id}: impact time exceeds the recorded Physics run duration")
    mass = _number(diagnostic.get("massKilograms"), f"run {run_id}.impactDiagnostics.massKilograms", 0)
    energy = _number(diagnostic.get("kineticEnergyJoules"), f"run {run_id}.impactDiagnostics.kineticEnergyJoules", 0)
    if mass <= 0:
        raise ProjectileIngestionError(f"run {run_id}: projectile mass must be positive")
    diagnostic_position = _vector(diagnostic.get("positionMetres"), f"run {run_id}.impactDiagnostics.positionMetres")
    diagnostic_velocity = _vector(diagnostic.get("velocityMetresPerSecond"), f"run {run_id}.impactDiagnostics.velocityMetresPerSecond")
    _vector(diagnostic.get("momentumKilogramMetresPerSecond"), f"run {run_id}.impactDiagnostics.momentumKilogramMetresPerSecond")
    if not _close(elapsed, diagnostic_time):
        raise ProjectileIngestionError(f"run {run_id}: impact time does not match Physics intersection state")
    for axis in ("x", "y", "z"):
        if not _close(position[axis], diagnostic_position[axis]) or not _close(velocity[axis], diagnostic_velocity[axis]):
            raise ProjectileIngestionError(f"run {run_id}: impact diagnostics do not match intersection {axis} state")
    diagnostic_units_value = diagnostic.get("units")
    if diagnostic_units_value is not None:
        diagnostic_units = _object(diagnostic_units_value, f"run {run_id}.impactDiagnostics.units")
        if diagnostic_units.get("mass") != "kg" or diagnostic_units.get("kineticEnergy") != "J":
            raise ProjectileIngestionError(f"run {run_id}: impact diagnostic units must declare kg and J")
    return {
        "runId": run_id,
        "targetId": target_id,
        "hit": True,
        "timeSeconds": diagnostic_time,
        "massKilograms": mass,
        "kineticEnergyJoules": energy,
    }


def ingest_projectile_records(document: dict[str, Any]) -> dict[str, Any]:
    """Validate Physics-owned projectile records and return SURPS outcome-band counts."""
    if (not isinstance(document, dict)
            or isinstance(document.get("schemaVersion"), bool)
            or document.get("schemaVersion") != 1):
        raise ProjectileIngestionError("input must be an object with schemaVersion 1")
    study_id = _text(document.get("studyId"), "studyId")
    source_revision = _text(document.get("physicsSourceRevision"), "physicsSourceRevision")
    if not re.fullmatch(r"[0-9a-fA-F]{40}", source_revision):
        raise ProjectileIngestionError("physicsSourceRevision must be a full 40-character Git commit SHA")
    target, target_id = _validate_target(document.get("target"))
    miss_band, hit_bands, band_ids = _validate_classification(document.get("classification"))
    trials = document.get("trials")
    if not isinstance(trials, list) or not trials:
        raise ProjectileIngestionError("trials must be a non-empty array")

    counts = {band_id: 0 for band_id in band_ids}
    source_runs: list[dict[str, Any]] = []
    seen_runs: set[str] = set()
    for index, trial in enumerate(trials):
        try:
            result = _validate_trial(trial, target_id, target["boundsMetres"])
        except ProjectileIngestionError as exc:
            raise ProjectileIngestionError(f"trials[{index}]: {exc}") from exc
        run_id = result["runId"]
        if run_id in seen_runs:
            raise ProjectileIngestionError(f"duplicate Physics runId: {run_id}")
        seen_runs.add(run_id)
        if not result["hit"]:
            band_id = miss_band
        else:
            energy = result["kineticEnergyJoules"]
            matches = [
                band["bandId"] for band in hit_bands
                if energy >= band["minimumJoules"]
                and (band["maximumJoules"] is None or energy < band["maximumJoules"])
            ]
            if len(matches) != 1:
                raise ProjectileIngestionError(f"run {run_id}: kinetic energy maps to {len(matches)} hit bands")
            band_id = matches[0]
        counts[band_id] += 1
        result["outcomeBandId"] = band_id
        try:
            canonical_trial = json.dumps(trial, sort_keys=True, separators=(",", ":"), allow_nan=False)
        except (TypeError, ValueError) as exc:
            raise ProjectileIngestionError(f"run {run_id}: source trial is not finite canonical JSON") from exc
        result["sourceRecordSha256"] = hashlib.sha256(canonical_trial.encode("utf-8")).hexdigest()
        source_runs.append(result)

    return {
        "schemaVersion": 1,
        "sourceKind": "physics-projectile-ingestion",
        "studyId": study_id,
        "physicsSourceRevision": source_revision.lower(),
        "target": {
            "bands": band_ids,
            "counts": counts,
        },
        "targetDefinition": target,
        "sampleCount": len(source_runs),
        "sourceRuns": source_runs,
        "classificationPolicy": {
            "missBandId": miss_band,
            "hitEnergyBands": hit_bands,
            "upperBoundsAreExclusive": True,
        },
        "limitations": [
            "This adapter validates and aggregates Physics-owned outputs; it does not execute or recompute Physics.",
            "The point-projectile/AABB intersection is not a material contact, penetration, deformation, or damage model.",
            "Incoming kinetic energy is a Physics diagnostic; the mapping from energy bands to SURPS outcomes is an explicit study policy.",
            "The adapter does not establish that trial inputs came from Gestures or represent a skill-conditioned population.",
        ],
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path, help="JSON containing source-pinned Physics projectile records")
    parser.add_argument("output", type=Path, nargs="?", help="Optional output path; defaults to stdout")
    args = parser.parse_args(argv)
    try:
        document = json.loads(
            args.input.read_text(encoding="utf-8"),
            object_pairs_hook=_reject_duplicate_json_keys,
        )
        report = ingest_projectile_records(document)
        rendered = json.dumps(report, indent=2, sort_keys=True) + "\n"
        if args.output:
            args.output.parent.mkdir(parents=True, exist_ok=True)
            args.output.write_text(rendered, encoding="utf-8")
        else:
            sys.stdout.write(rendered)
    except (OSError, json.JSONDecodeError, ProjectileIngestionError) as exc:
        print(f"SURPS Physics projectile ingestion failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
