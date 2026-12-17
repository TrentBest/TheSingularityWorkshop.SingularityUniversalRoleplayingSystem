# Physics projectile ingestion for SURPS

**Status:** source-pinned input adapter implemented; live multi-trial Physics sampling and Gestures-to-Physics orchestration remain external integration gates. Input shape: [physics-projectile-ingestion.schema.json](../schemas/physics-projectile-ingestion.schema.json).

## Responsibility boundary

The adapter consumes JSON exported from Physics' existing domain-owned contracts:

- `ProjectileExperimentRunRecord` (`kinematics.constant-acceleration-projectile`) supplies the exact experiment definition, logical samples, coordinate convention, units, and run identity.
- `ProjectileTargetIntersectionResult` (`collision.constant-acceleration-point-vs-aabb`) supplies the Physics-computed point-projectile/AABB hit or miss and, for a hit, the intersection state.
- `ProjectileImpactDiagnosticsResult` (`collision.projectile-impact-diagnostics`) supplies incoming impact time, position, velocity, declared mass, momentum, and kinetic energy for a confirmed hit.

The adapter does not execute the Physics solver, recalculate intersections, or recompute momentum/energy. Its command-line parser rejects duplicate JSON object member names at any nesting depth before validation, preventing ambiguous last-value-wins interpretation from entering the source-record digest chain. It validates model/schema identity, source revision, SI units, coordinate convention, sample count/timing, run and target identities, and agreement between the Physics intersection state and impact diagnostics. A mismatch rejects the trial rather than silently reconciling it. Numeric measurements must be finite and representable by the adapter's numeric model; oversized integers and non-finite values are rejected as input errors. Version and completed-step fields are also checked strictly so JSON booleans cannot masquerade as integer value `1`.

## Run it

```sh
python scripts/surps_physics_projectile_ingest.py INPUT.json OUTPUT.json
python scripts/surps_dice_calibration.py OUTPUT.json-with-candidates.json REPORT.json
```

The ingestion output contains a `target.bands` vocabulary and `target.counts` histogram compatible with the exact dice analyzer. Add the study's explicit dice candidates and optional acceptance threshold before running that analyzer. The adapter never invents candidate mappings.

Input requires:
- a study ID and full 40-character Physics source commit SHA;
- one fixed target ID, its AABB bounds in metres, and right-handed z-up coordinate convention;
- an explicit miss band and contiguous hit-energy bands in joules (lower bound inclusive, upper bound exclusive; final upper bound is unbounded);
- one Physics run record and matching intersection result per trial;
- matching impact diagnostics for every confirmed hit, and no diagnostics for a miss.

The supplied energy thresholds are SURPS study policy, not Physics material properties or damage thresholds. The output preserves each run ID, target ID, hit/miss, selected band, and incoming energy for audit.

## Scientific and model limitations

Physics' current point-projectile model is idealized. Its AABB intersection does not model projectile radius, target rotation/motion, drag, spin, contact response, penetration, deformation, or damage. Impact diagnostics report incoming momentum and kinetic energy only. The adapter's hit-energy bands therefore describe a declared SURPS classification policy; they must not be presented as physical damage tiers.

This adapter also does not prove that trials came from Gestures, are independent, or represent a skill-conditioned population. The current Gestures experience profile and evaluator affect bounded speed and root lateral offset only. They do not yet provide launch-angle or aim-error variation. A source SHA pins provenance but does not by itself prove that a run was generated from a particular upstream commit; the producer must retain the exact build/source evidence.

The synthetic regression fixture built by the tests is only an adapter contract test. It is not Physics evidence, a measured population, an archery calibration, or a published tabletop rule.
