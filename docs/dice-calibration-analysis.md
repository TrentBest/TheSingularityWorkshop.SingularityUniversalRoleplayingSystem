# SURPS exact dice-distribution analysis

**Status:** deterministic analyzer and finite-sample uncertainty diagnostics implemented; upstream physical calibration remains pending.

## Responsibility

This SURPS-owned tool compares a supplied empirical outcome-band histogram with explicit tabletop dice candidates. It does not sample Gestures, calculate trajectories, interpret Physics payloads, or invent the mapping from physical outcomes to game outcomes.

Run it with:

```sh
python scripts/surps_dice_calibration.py \
  docs/examples/synthetic-dice-calibration.example.json \
  /tmp/surps-dice-calibration-report.json
```

The command is standard-library-only and deterministic. It enumerates each candidate's exact integer outcome counts by convolution, converts those counts to exact rational probabilities, maps each possible total through the candidate's declared inclusive outcome ranges, and computes total-variation distance:

\[
D_{TV}(P,Q)=\frac{1}{2}\sum_j |P_j-Q_j|.
\]

The report also exposes maximum per-band absolute error, the exact number of equally likely raw dice outcomes, the best candidate overall, and the best candidate per adapter family. Candidates are ranked by distance with stable tie-breakers. A candidate is marked accepted only when the input explicitly supplies an `acceptanceThreshold`; the analyzer does not invent a universal tolerance.

## Finite-sample uncertainty

For every observed target band, the report includes a two-sided 95% Wilson score interval for that band's empirical proportion. Each interval includes its observed count, common sample count, point estimate, confidence level, method, and lower/upper bounds.

These are **marginal per-band intervals**, not simultaneous family-wise intervals across the full outcome vocabulary. They assume independent binomial observations for the individual band indicator. They do not correct selection bias, clustered/dependent observations, an unrepresentative sample, or errors in how outcomes were classified. The intervals are descriptive uncertainty diagnostics only: they do not alter candidate ranking and are not silently substituted for the explicitly configured total-variation acceptance threshold.

## Input contract

The command-line parser rejects duplicate object member names at any nesting depth before domain validation. It does not rely on JSON parsers' differing last-value-wins behavior; ambiguous source documents fail as input errors.

A version-1 input contains:

- `target.bands`: the ordered vocabulary of outcome-band IDs;
- `target.counts`: observed counts keyed by exactly those IDs;
- `candidates`: explicit dice expressions and explicit roll-total-to-band ranges;
- optional `acceptanceThreshold`: a finite numeric study policy value in [0, 1] (non-finite floats and out-of-range integers are rejected without lossy float coercion);
- optional `sourceKind` and `label` for provenance/display.

The total observed sample count must be positive and no greater than 2^53 (9,007,199,254,740,992), the largest integer exactly representable by the analyzer's IEEE-754 binary64 uncertainty calculations. Larger counts are rejected as input errors before Wilson interval evaluation; this is a numerical-model boundary, not a cap on the number of physical trials SURPS may retain or archive.

Every candidate must map every target band exactly once. Its inclusive integer ranges must be contiguous, non-overlapping, and cover every possible total from the minimum to maximum roll. An omitted or `null` maximum denotes an open-ended range and is permitted only on the final band. D6-pool candidates may contain only d6; polyhedral candidates may use the standard d4/d6/d8/d10/d12/d20 set. Dice are independent fair dice in this exact enumeration model. To keep exact convolution bounded, the analyzer rejects any single candidate whose raw equally likely outcome space exceeds 2,000,000 combinations; this is a computational safety limit, not a game-design limit.

The outcome-band mapping is a rules-design input. It is not learned from the histogram and is not inferred from the physical measurement. Different candidates may have different explicit mappings, but those mappings must be reviewed as part of the game design and versioned with the study.

## Synthetic proving fixture

[`synthetic-dice-calibration.example.json`](examples/synthetic-dice-calibration.example.json) is deliberately labelled `synthetic-test-fixture`. Its 100 outcomes and mappings are hand-authored test data, not Gestures samples, Physics run records, archery odds, or a calibrated SURPS rule. The regression suite checks exact 2d6 enumeration, total-variation distance, Wilson interval bounds and edge cases, adapter-family ranking, invalid mapping rejection, and deterministic CLI output.

## Current boundary and next gates

Implemented here: deterministic exact PMF enumeration for explicit candidates, outcome-band mapping validation, total-variation and per-band error reporting, marginal Wilson intervals for finite sample proportions, stable candidate ranking, and a CLI regression fixture.

Not implemented by this analyzer: candidate-expression generation/search-space construction, simultaneous multinomial confidence regions, Gestures sampling, or a calibrated sourcebook projection. Candidate validation also rejects non-finite thresholds, malformed family/schema values, and expressions exceeding the 2,000,000-outcome exact-enumeration budget before convolution. Raw Physics projectile ingestion and source-run reconciliation are implemented separately by [`surps_physics_projectile_ingest.py`](../scripts/surps_physics_projectile_ingest.py); see [Physics projectile ingestion](physics-projectile-ingestion.md) for the source-pinned adapter contract. The adapter produces validated SURPS outcome-band counts for this analyzer, but no real multi-trial Physics dataset has yet been supplied and exercised end to end. The next integration increment is to run that adapter against actual Physics-produced records, retain the producer's exact source/build evidence, and bind the resulting measured counts and artifacts to the calibration-study provenance schema. Archery remains gated on Gestures' missing launch/aim variation channels; a Physics record adapter alone does not create skill-conditioned archery evidence.
