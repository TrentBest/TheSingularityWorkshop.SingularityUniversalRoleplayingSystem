# SURPS exact dice-distribution analysis

**Status:** first deterministic analyzer implemented; upstream physical calibration remains pending.

## Responsibility

This SURPS-owned tool compares a supplied empirical outcome-band histogram with explicit tabletop dice candidates. It does not sample Gestures, calculate trajectories, interpret Physics payloads, or invent the mapping from physical outcomes to game outcomes.

Run it with:

\`\`\`sh
python scripts/surps_dice_calibration.py \
  docs/examples/synthetic-dice-calibration.example.json \
  /tmp/surps-dice-calibration-report.json
\`\`\`

The command is standard-library-only and deterministic. It enumerates each candidate's exact integer outcome counts by convolution, converts those counts to exact rational probabilities, maps each possible total through the candidate's declared inclusive outcome ranges, and computes total-variation distance:

\[
D_{TV}(P,Q)=\frac{1}{2}\sum_j |P_j-Q_j|.
\]

The report also exposes maximum per-band absolute error, the exact number of equally likely raw dice outcomes, the best candidate overall, and the best candidate per adapter family. Candidates are ranked by distance with stable tie-breakers. A candidate is marked accepted only when the input explicitly supplies an \`acceptanceThreshold\`; the analyzer does not invent a universal tolerance.

## Input contract

A version-1 input contains:

- \`target.bands\`: the ordered vocabulary of outcome-band IDs;
- \`target.counts\`: observed counts keyed by exactly those IDs;
- \`candidates\`: explicit dice expressions and explicit roll-total-to-band ranges;
- optional \`acceptanceThreshold\`: a study policy value in [0, 1];
- optional \`sourceKind\` and \`label\` for provenance/display.

Every candidate must map every target band exactly once. Its inclusive integer ranges must be contiguous, non-overlapping, and cover every possible total from the minimum to maximum roll. D6-pool candidates may contain only d6; polyhedral candidates may use the standard d4/d6/d8/d10/d12/d20 set. Dice are independent fair dice in this exact enumeration model.

The outcome-band mapping is a rules-design input. It is not learned from the histogram and is not inferred from the physical measurement. Different candidates may have different explicit mappings, but those mappings must be reviewed as part of the game design and versioned with the study.

## Synthetic proving fixture

[\`synthetic-dice-calibration.example.json\`](examples/synthetic-dice-calibration.example.json) is deliberately labelled \`synthetic-test-fixture\`. Its 100 outcomes and mappings are hand-authored test data, not Gestures samples, Physics run records, archery odds, or a calibrated SURPS rule. The regression suite checks exact 2d6 enumeration, total-variation distance, adapter-family ranking, invalid mapping rejection, and deterministic CLI output.

## Current boundary and next gates

Implemented here: deterministic exact PMF enumeration for explicit candidates, outcome-band mapping validation, total-variation and per-band error reporting, stable candidate ranking, and a CLI regression fixture.

Not implemented here: candidate-expression generation/search-space construction, confidence intervals for finite empirical samples, raw Physics record ingestion, source-run reconciliation, Gestures sampling, or a calibrated sourcebook projection. The next integration increment should adapt one real Physics experiment record without changing Physics ownership, then bind the resulting measured band counts and source artifacts to the calibration-study provenance schema. Archery remains gated on Gestures' missing launch/aim variation channels and Physics' actual experiment record adapter.
