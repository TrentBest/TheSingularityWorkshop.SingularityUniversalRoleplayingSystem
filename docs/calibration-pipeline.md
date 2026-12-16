# SURPS Workshop Calibration Pipeline

**Status:** contract and schema established; end-to-end Gestures → Physics → SURPS archery calibration is not yet verified.  
**Canonical schema:** [`calibration-study.schema.json`](../schemas/calibration-study.schema.json)  
**First proving ground:** [issue #20 — Calibration pipeline](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/20)

## Purpose

SURPS derives its tabletop procedures from the behavior that the digital model produces. Dice are a human-scale adapter, not the source of physical truth. The expensive sampling and fitting work happens during authoring/calibration; tabletop play consumes a versioned, auditable result, while digital play can evaluate the richer model directly.

The first vertical slice is archery: a defined bow-draw/release procedure, skill-conditioned movement variation, a controlled environment and target, authoritative Physics outcome records, and two candidate tabletop projections (D6 and standard polyhedral dice).

## Ownership is non-negotiable

| Domain | Owns | Must not own |
|---|---|---|
| Gestures | Ideal procedure definitions, experience/skill variation envelopes, deterministic seeded sampling, evaluated poses and motion traces | Physics impact truth, SURPS dice or game mechanics |
| Physics | SI-unit trajectory/contact evaluation, impulse, momentum, kinetic energy, material interaction and authoritative run records | Skill progression, tabletop difficulty or dice translation |
| SURPS | Study/provenance schema, statistical analysis, outcome bands, dice search/selection, tolerances and sourcebook projection | A replacement gesture sampler or physics engine |
| StoryBuilder | Fictional canon, campaign, scene and character continuity | Physical measurements or rules adjudication |
| Renderer / Visualize | Visualization of sourced traces and distributions | Authoritative simulation outcomes |

The Gesture names in issue #20—`GestureDefinition`, `GestureExperienceProfiles`, and `EvaluatedPose`—identify the upstream procedure/sampling area to inspect. Physics' current development source concretely exposes `ProjectileExperimentRunRecord`, `ProjectileTargetIntersection`, and `ProjectileImpactDiagnostics`; the shared `PHYSICS_RUN_RECORD_CONTRACT` remains a proposed interoperability envelope, not a universal runtime type. The SURPS adapter consumes those actual domain-owned shapes and preserves their identities and SI-unit boundaries.

## Pipeline

1. **Freeze the study inputs.** Identify the exact procedure definition and revision, skill/experience profile and variation parameters, target geometry/material, environment, units, and provider revisions.
2. **Sample deterministically.** Run a declared number of trials with a recorded seed and sampler version for each skill tier. Retain individual trace/run identifiers or immutable source artifacts; a summary alone is not enough to reproduce or audit a result.
3. **Resolve physical outcomes.** Physics evaluates the sampled motion and emits its authoritative SI-unit records. SURPS does not recalculate impact energy from a second approximate physics model.
4. **Ingest and reconcile source records.** The implemented [`surps_physics_projectile_ingest.py`](../scripts/surps_physics_projectile_ingest.py) adapter validates source-pinned `ProjectileExperimentRunRecord`, `ProjectileTargetIntersectionResult`, and `ProjectileImpactDiagnosticsResult` payloads, reconciles run/target/state identity, and emits SURPS miss/energy-band counts. See [Physics projectile ingestion](physics-projectile-ingestion.md). This is a separate preprocessor, not a Physics solver or universal run-record abstraction. Its regression fixture is synthetic; actual multi-trial Physics output has not yet been exercised end to end.
5. **Analyze the empirical distribution.** Preserve event counts, hit/threshold rates, conditional impact distributions, mean, variance, quantiles, tails and relevant correlations. Separate unconditional outcomes (including misses) from conditional metrics (such as energy on valid hits).
6. **Fit candidate dice adapters.** Search the permitted D6-pool and polyhedral expression spaces against the empirical distribution and declared gameplay thresholds. Do not select a die size by intuition or equate a higher die size with expertise.
7. **Validate and publish.** Compare the candidate and empirical distributions, report error by outcome band and tail event, reject candidates outside tolerance, and publish the accepted adapter with full provenance into the relevant sourcebook view.
8. **Invalidate on changed inputs.** A change to procedure, variation profile, Physics, target, environment, units, sampler, or mapping algorithm requires a new study revision. Never silently reuse a stale calibration.

## Skill is a distribution, not a flat bonus

Skill conditions the distribution of executed motion. Lower experience may have a wider bounded deviation from the ideal procedure; greater experience can narrow selected dimensions while preserving non-zero, non-identical variation. This is not a requirement that every expert outcome be closer to an ideal in every context: expert actions may intentionally trade risk, speed, concealment, or difficulty.

Model the dimensions that matter to the procedure—such as release angle, draw length, alignment, timing, and effector velocity—rather than collapsing all variation into one arbitrary scalar. Preserve correlations where the provider model supports them. A skill profile is an input to the sampler, not a dice modifier.

### Current provider maturity gate

The current Gestures development documentation is explicit: its implemented experience-profile sampler bounds the evaluator's **speed and root lateral-offset channels only**. It does not yet implement per-joint competence, aim error, release-angle dispersion, weapon accuracy, or skill-driven articulation. Its archery ghost-arrow forecast and skill-shaped accuracy landscape are design direction, not a present provider capability. See [Adaptive Gesture Guidance](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/blob/development/docs/ADAPTIVE_GESTURE_GUIDANCE.md) and [Procedure to Physical Action](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/blob/development/docs/PROCEDURE_TO_PHYSICAL_ACTION.md).

Therefore, the archery study must not claim a skill-dependent hit distribution until Gestures implements and tests the needed launch/aim channels (or a different, already-supported measured channel is deliberately selected). This is a real upstream dependency, not something SURPS may simulate with invented offsets. The first SURPS increment can validate the study envelope and dice-analysis method against a supplied, clearly labelled fixture; it cannot claim end-to-end physical archery calibration yet.

Physics has a related boundary: its [run-record contract](https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/PHYSICS_RUN_RECORD_CONTRACT.md) is a proposed interoperability envelope, not a universal runtime type. The actual projectile run record stores the declared experiment and sampled states; the point/AABB intersection API reports a confirmed geometric hit or miss; and `ProjectileImpactDiagnostics` derives incoming momentum and kinetic energy for a confirmed hit. It does not infer impulse, deformation, penetration, damage, or energy transfer. The [SURPS ingestion adapter](physics-projectile-ingestion.md) validates and aggregates these provider-owned outputs without reproducing Physics calculations.

## Statistical contract

For outcomes (Y_1,\ldots,Y_N), the empirical cumulative distribution is

\[
\widehat F_N(y)=\frac{1}{N}\sum_{i=1}^{N}\mathbf{1}(Y_i\le y).
\]

For every study, retain at least:

- total observed sample count and counts for miss, glancing contact, solid hit, and other explicitly defined bands;
- hit/threshold probability and its uncertainty interval;
- conditional impact metrics on valid hits (mean, standard deviation or robust spread, quantiles and tails);
- relevant joint/correlation information where it affects outcomes;
- outlier and invalid-sample policy, with rejected samples counted and explained.

Do not fit a normal distribution by default. Empirical distributions may be skewed, multimodal, bounded, or heavy-tailed. Parametric fits are optional approximations and must be validated against the empirical sample.

For a measured event rate \(\hat p=k/N\), report an interval (Wilson or another declared method) rather than presenting a finite-sample estimate as exact. Sample size is a study parameter; stop rules should be based on uncertainty and the precision required by the decision, not on an unexplained claim that a number of simulations is “massive enough.”

## Dice translation and fidelity

The adapter is a discrete distribution. A candidate expression must be evaluated by enumerating its exact probability mass function (or by a reproducible, sufficiently powered sample where enumeration is infeasible). Compare it with the calibrated target distribution after explicitly defining the mapping from physical outcome to tabletop result.

Use a declared distance/score and report it, rather than hiding the trade-off in a single modifier. At minimum evaluate:

- probability of miss / hit and important thresholds;
- expected outcome and spread;
- selected quantiles and tail probabilities;
- critical/exceptional outcome rates, if the game defines them;
- error for each gameplay-important outcome band.

A possible baseline is total variation distance between discrete outcome bins:

\[
D_{TV}(P,Q)=\frac{1}{2}\sum_j |P_j-Q_j|.
\]

The final metric and acceptance threshold are per adapter/study policy and must be versioned. A candidate that matches mean damage but materially changes miss, critical, or catastrophic-failure frequency is not an acceptable match. D6 and polyhedral adapters may expose different granularity; report their error independently. No adapter is required to match every continuous physical measurement exactly.

**Important:** D&D-style polyhedral dice are a presentation vocabulary, not a borrowed probability model. SURPS derives the expression and labels from its own calibrated distribution. Familiar dice are permitted; inherited arbitrary tables are not.

## Data and provenance

The schema records:
- stable study identity and status;
- procedure and skill-profile identity;
- deterministic sampling method, sample count, seed and sampler version;
- target and environmental revisions;
- exact Gestures, Physics and SURPS source revisions;
- SI-unit declaration and Physics run-record contract;
- measured outcome summaries and candidate/accepted dice adapters when available;
- explicit limitations.

A `planned` record is not evidence of sampling. A `sampled` record requires actual source run evidence before analysis. An `analyzed` record requires measured summaries and candidate adapter comparisons. An `approved` record requires accepted mappings and a reviewable provenance chain. Schema validity alone does not certify scientific validity or provider correctness.

## First archery vertical slice

1. Inspect current `development` revisions of Gestures and Physics and record their exact commit SHAs and actual contract files.
2. Inspect the actual Gesture evaluator and skill-profile channels. Add and test the missing release/aim dimensions in Gestures before claiming skill-conditioned archery accuracy; then select at least three real provider profiles (Novice, Trained, Veteran) only if they exist. Do not fabricate profile names or values if providers do not supply them.
3. Define a controlled target and environment, including units and geometry/material revisions.
4. Run deterministic samples with multiple seeds and retain raw/trace evidence.
5. Verify Physics run records and reconcile sample counts, rejected trials and physical units.
6. Derive hit/threshold bands and conditional impact distributions.
7. Enumerate candidate D6 and polyhedral expressions; compare distribution error and gameplay thresholds.
8. Publish the approved calibration as a sourcebook projection with a reproducible digital fixture.

Until this sequence is complete, any archery odds or dice expressions shown in a book or Pages demo must be labelled illustrative or provisional—not simulation-derived.

## Pages and StoryBuilder presentation

The SURPS destination should present the calibration story as an inspectable workshop exhibit: an ideal procedure, skill-conditioned variation envelopes, trace playback, impact distribution, and a side-by-side dice projection. The exhibit must distinguish measured data from authored illustration and show the source revisions behind every measured plot.

StoryBuilder coordinates the opening narrative and visitor handoff; SURPS owns the calibration facts. Renderer/Visualize may present the evidence, but must not synthesize missing measurements. The current Singularity Games Shop remains an illustrated 2D Pages prototype; this calibration contract does not imply a walkable FPS or a live simulation.

## Current implementation truth

Implemented: versioned study schema and planning example; a deterministic SURPS analyzer that exactly enumerates explicit dice candidates, validates roll-total-to-band mappings, computes total-variation and per-band error, and ranks D6-pool/polyhedral candidates; and a synthetic-only regression fixture. See [Exact dice-distribution analysis](dice-calibration-analysis.md). The analyzer now reports two-sided 95% Wilson score intervals for each supplied outcome band's empirical proportion. These are marginal per-band diagnostics (not simultaneous family-wise intervals), assume independent binomial observations, and do not correct sampling bias, dependence, or classification error. They do not change candidate ranking or replace the explicitly configured total-variation acceptance threshold.

Not yet implemented: candidate-expression generation, simultaneous multinomial confidence regions, production sampler invocation, the Gestures release/aim variation channels needed for skill-conditioned archery, a calibrated archery dataset, an approved sourcebook entry, and an interactive evidence exhibit. The SURPS Physics projectile-record ingestion adapter is implemented and has synthetic regression coverage, but ingestion has not yet been verified against real multi-trial Physics output. These remain explicit integration gates.
