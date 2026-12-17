#!/usr/bin/env python3
"""Exact, deterministic SURPS dice-expression comparison against supplied outcome bands.

This module does not sample Gestures or resolve Physics. It consumes an explicitly
banded empirical histogram and candidate dice-to-band mappings, then enumerates
each candidate's exact probability mass function.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from collections import Counter
from fractions import Fraction
from pathlib import Path
from typing import Any


STANDARD_POLYHEDRAL = {4, 6, 8, 10, 12, 20}
MAX_EXACT_OUTCOMES = 2_000_000
MAX_STATISTICAL_SAMPLE_COUNT = 2**53
WILSON_95_Z = 1.959963984540054


class CalibrationInputError(ValueError):
    """Raised when a calibration input is ambiguous or internally inconsistent."""


def _reject_duplicate_json_keys(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    """Reject duplicate object members instead of silently accepting the last value."""
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise CalibrationInputError(f"duplicate JSON object key: {key}")
        result[key] = value
    return result


def _integer(value: Any, label: str, minimum: int | None = None) -> int:
    if isinstance(value, bool) or not isinstance(value, int):
        raise CalibrationInputError(f"{label} must be an integer")
    if minimum is not None and value < minimum:
        raise CalibrationInputError(f"{label} must be at least {minimum}")
    return value


def _validate_target(target: dict[str, Any]) -> tuple[list[str], dict[str, int], int]:
    bands = target.get("bands")
    counts = target.get("counts")
    if not isinstance(bands, list) or not bands:
        raise CalibrationInputError("target.bands must be a non-empty array")
    if not isinstance(counts, dict):
        raise CalibrationInputError("target.counts must be an object keyed by band id")

    band_ids: list[str] = []
    for index, band in enumerate(bands):
        if not isinstance(band, dict) or not isinstance(band.get("id"), str) or not band["id"].strip():
            raise CalibrationInputError(f"target.bands[{index}].id must be a non-empty string")
        if band["id"] in band_ids:
            raise CalibrationInputError(f"duplicate target band id: {band['id']}")
        band_ids.append(band["id"])

    if set(counts) != set(band_ids):
        raise CalibrationInputError("target.counts keys must exactly match target band ids")
    normalized: dict[str, int] = {}
    for band_id in band_ids:
        normalized[band_id] = _integer(counts[band_id], f"target.counts.{band_id}", 0)
    total = sum(normalized.values())
    if total <= 0:
        raise CalibrationInputError("target counts must contain at least one observed outcome")
    if total > MAX_STATISTICAL_SAMPLE_COUNT:
        raise CalibrationInputError(
            "target sample count exceeds the exact-integer statistical limit "
            f"of {MAX_STATISTICAL_SAMPLE_COUNT:,}"
        )
    return band_ids, normalized, total


def _wilson_interval(successes: int, trials: int) -> tuple[float, float]:
    """Return the two-sided 95% Wilson score interval for one binomial proportion."""
    proportion = successes / trials
    z_squared = WILSON_95_Z ** 2
    denominator = 1 + z_squared / trials
    center = (proportion + z_squared / (2 * trials)) / denominator
    margin = (
        WILSON_95_Z
        * math.sqrt(proportion * (1 - proportion) / trials + z_squared / (4 * trials ** 2))
        / denominator
    )
    return max(0.0, center - margin), min(1.0, center + margin)


def _dice_support(sides: list[int], modifier: int) -> Counter[int]:
    distribution: Counter[int] = Counter({modifier: 1})
    for die_index, side_count in enumerate(sides):
        side_count = _integer(side_count, f"dice[{die_index}]", 2)
        next_distribution: Counter[int] = Counter()
        for subtotal, ways in distribution.items():
            for face in range(1, side_count + 1):
                next_distribution[subtotal + face] += ways
        distribution = next_distribution
    return distribution


def _map_to_bands(
    raw_distribution: Counter[int],
    ranges: list[dict[str, Any]],
    expected_band_ids: set[str],
) -> tuple[dict[str, Fraction], int]:
    if not isinstance(ranges, list) or not ranges:
        raise CalibrationInputError("candidate.outcomeBands must be a non-empty array")

    normalized_ranges: list[tuple[int, int | None, str]] = []
    seen_ids: set[str] = set()
    for index, item in enumerate(ranges):
        if not isinstance(item, dict):
            raise CalibrationInputError(f"candidate.outcomeBands[{index}] must be an object")
        band_id = item.get("id")
        if not isinstance(band_id, str) or band_id not in expected_band_ids:
            raise CalibrationInputError(f"candidate.outcomeBands[{index}].id is not a target band")
        minimum = _integer(item.get("minimum"), f"candidate.outcomeBands[{index}].minimum")
        maximum = item.get("maximum")
        if maximum is not None:
            maximum = _integer(maximum, f"candidate.outcomeBands[{index}].maximum")
            if maximum < minimum:
                raise CalibrationInputError(f"candidate outcome band {band_id} has maximum below minimum")
        if maximum is None and index != len(ranges) - 1:
            raise CalibrationInputError(
                f"candidate outcome band {band_id} with no maximum must be the final range"
            )
        if band_id in seen_ids:
            raise CalibrationInputError(f"candidate maps target band more than once: {band_id}")
        seen_ids.add(band_id)
        normalized_ranges.append((minimum, maximum, band_id))

    if seen_ids != expected_band_ids:
        raise CalibrationInputError("candidate.outcomeBands must map every target band exactly once")
    normalized_ranges.sort(key=lambda item: item[0])

    minimum_roll = min(raw_distribution)
    maximum_roll = max(raw_distribution)
    cursor = minimum_roll
    for lower, upper, band_id in normalized_ranges:
        effective_upper = maximum_roll if upper is None else upper
        if lower > cursor:
            raise CalibrationInputError(f"candidate outcome mapping leaves roll totals unmapped before band {band_id}")
        if lower < cursor:
            raise CalibrationInputError(f"candidate outcome mapping overlaps before band {band_id}")
        if effective_upper < lower:
            raise CalibrationInputError(f"candidate outcome mapping has an empty range for band {band_id}")
        cursor = effective_upper + 1
    if cursor <= maximum_roll:
        raise CalibrationInputError("candidate outcome mapping does not cover the maximum possible roll")

    ways_by_band: Counter[str] = Counter()
    total_ways = sum(raw_distribution.values())
    for roll, ways in raw_distribution.items():
        matches = [
            band_id for lower, upper, band_id in normalized_ranges
            if roll >= lower and (upper is None or roll <= upper)
        ]
        if len(matches) != 1:
            raise CalibrationInputError(f"roll total {roll} maps to {len(matches)} outcome bands")
        ways_by_band[matches[0]] += ways
    return (
        {band_id: Fraction(ways_by_band[band_id], total_ways) for band_id in expected_band_ids},
        total_ways,
    )


def analyze_calibration(document: dict[str, Any]) -> dict[str, Any]:
    """Rank explicit dice candidates by exact total-variation distance."""
    if (not isinstance(document, dict)
            or isinstance(document.get("schemaVersion"), bool)
            or document.get("schemaVersion") != 1):
        raise CalibrationInputError("input must be an object with schemaVersion 1")
    target = document.get("target")
    if not isinstance(target, dict):
        raise CalibrationInputError("target must be an object")
    band_ids, counts, sample_count = _validate_target(target)
    target_probabilities = {
        band_id: Fraction(counts[band_id], sample_count) for band_id in band_ids
    }
    target_uncertainty = {
        band_id: {
            "observedCount": counts[band_id],
            "sampleCount": sample_count,
            "observedProportion": round(float(target_probabilities[band_id]), 12),
            "confidenceLevel": 0.95,
            "method": "wilson-score",
            "lower": round(_wilson_interval(counts[band_id], sample_count)[0], 12),
            "upper": round(_wilson_interval(counts[band_id], sample_count)[1], 12),
        }
        for band_id in band_ids
    }
    threshold_value = document.get("acceptanceThreshold")
    threshold = None
    if threshold_value is not None:
        if (isinstance(threshold_value, bool)
                or not isinstance(threshold_value, (int, float))
                or (isinstance(threshold_value, float) and not math.isfinite(threshold_value))):
            raise CalibrationInputError("acceptanceThreshold must be a finite number")
        if threshold_value < 0 or threshold_value > 1:
            raise CalibrationInputError("acceptanceThreshold must be between 0 and 1")
        threshold = Fraction(str(threshold_value))

    candidates = document.get("candidates")
    if not isinstance(candidates, list) or not candidates:
        raise CalibrationInputError("candidates must be a non-empty array")

    candidate_ids: set[str] = set()
    results: list[dict[str, Any]] = []
    for index, candidate in enumerate(candidates):
        if not isinstance(candidate, dict):
            raise CalibrationInputError(f"candidates[{index}] must be an object")
        candidate_id = candidate.get("id")
        if not isinstance(candidate_id, str) or not candidate_id.strip():
            raise CalibrationInputError(f"candidates[{index}].id must be a non-empty string")
        if candidate_id in candidate_ids:
            raise CalibrationInputError(f"duplicate candidate id: {candidate_id}")
        candidate_ids.add(candidate_id)

        family = candidate.get("family")
        if not isinstance(family, str) or family not in {"d6-pool", "polyhedral"}:
            raise CalibrationInputError(f"candidate {candidate_id} family must be d6-pool or polyhedral")
        dice = candidate.get("dice")
        if not isinstance(dice, list) or not dice:
            raise CalibrationInputError(f"candidate {candidate_id} must declare at least one die")
        sides = [_integer(side, f"candidate {candidate_id}.dice", 2) for side in dice]
        if family == "d6-pool" and any(side != 6 for side in sides):
            raise CalibrationInputError(f"candidate {candidate_id} d6-pool may contain only d6 dice")
        if family == "polyhedral" and any(side not in STANDARD_POLYHEDRAL for side in sides):
            raise CalibrationInputError(
                f"candidate {candidate_id} uses a die outside the standard d4/d6/d8/d10/d12/d20 set"
            )
        exact_outcome_bound = 1
        for side_count in sides:
            exact_outcome_bound *= side_count
            if exact_outcome_bound > MAX_EXACT_OUTCOMES:
                raise CalibrationInputError(
                    f"candidate {candidate_id} exceeds the exact enumeration limit "
                    f"of {MAX_EXACT_OUTCOMES:,} raw outcomes"
                )
        modifier = _integer(candidate.get("modifier", 0), f"candidate {candidate_id}.modifier")
        raw = _dice_support(sides, modifier)
        probabilities, outcome_count = _map_to_bands(
            raw, candidate.get("outcomeBands"), set(band_ids)
        )
        absolute_errors = {
            band_id: abs(probabilities[band_id] - target_probabilities[band_id])
            for band_id in band_ids
        }
        distance = sum(absolute_errors.values(), Fraction(0, 1)) / 2
        results.append({
            "id": candidate_id,
            "family": family,
            "expression": " + ".join(f"d{side}" for side in sides)
                + (f" {modifier:+d}" if modifier else ""),
            "dice": sides,
            "modifier": modifier,
            "exactOutcomeCount": outcome_count,
            "probabilities": probabilities,
            "totalVariationDistance": distance,
            "maximumBandAbsoluteError": max(absolute_errors.values()),
            "acceptedByConfiguredThreshold": (
                None if threshold is None else distance <= threshold
            ),
        })

    results.sort(key=lambda item: (
        item["totalVariationDistance"],
        len(item["dice"]),
        abs(item["modifier"]),
        tuple(item["dice"]),
        item["modifier"],
        item["id"],
    ))

    def probability_map(values: dict[str, Fraction]) -> dict[str, float]:
        return {key: round(float(value), 12) for key, value in values.items()}

    serialized = []
    for result in results:
        serialized.append({
            key: (probability_map(value) if key == "probabilities" else
                  round(float(value), 12) if isinstance(value, Fraction) else value)
            for key, value in result.items()
        })

    best_by_family: dict[str, str] = {}
    for result in results:
        best_by_family.setdefault(result["family"], result["id"])

    return {
        "schemaVersion": 1,
        "sourceKind": document.get("sourceKind", "unspecified"),
        "label": document.get("label", ""),
        "sampleCount": sample_count,
        "targetProbabilities": probability_map(target_probabilities),
        "targetUncertainty": {
            "method": "wilson-score",
            "confidenceLevel": 0.95,
            "interpretation": "Per-band marginal intervals; they are not simultaneous family-wise intervals.",
            "bands": target_uncertainty,
        },
        "metric": "total-variation-distance",
        "acceptanceThreshold": document.get("acceptanceThreshold"),
        "bestCandidateId": results[0]["id"],
        "bestCandidateByFamily": best_by_family,
        "candidates": serialized,
        "limitations": [
            "This analysis consumes supplied outcome-band counts; it does not sample Gestures or resolve Physics.",
            "Each candidate's explicit roll-total-to-outcome mapping is a game-design input, not inferred physical truth.",
            "Exact dice probabilities do not establish that the source histogram is measured, representative, or scientifically valid.",
            "Wilson intervals quantify marginal binomial sampling uncertainty only; they do not correct biased sampling or dependence between observations.",
            "The per-band Wilson intervals are not simultaneous confidence intervals across all bands.",
            "Acceptance is evaluated only when the caller supplies an explicit acceptanceThreshold; interval overlap is not used as an acceptance test.",
        ],
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path, help="JSON document with outcome bands and candidate mappings")
    parser.add_argument("output", type=Path, nargs="?", help="Optional report path; defaults to stdout")
    args = parser.parse_args(argv)
    try:
        document = json.loads(
            args.input.read_text(encoding="utf-8"),
            object_pairs_hook=_reject_duplicate_json_keys,
        )
        report = analyze_calibration(document)
        rendered = json.dumps(report, indent=2, sort_keys=True) + "\n"
        if args.output:
            args.output.parent.mkdir(parents=True, exist_ok=True)
            args.output.write_text(rendered, encoding="utf-8")
        else:
            sys.stdout.write(rendered)
    except (OSError, json.JSONDecodeError, CalibrationInputError) as exc:
        print(f"SURPS dice calibration failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
