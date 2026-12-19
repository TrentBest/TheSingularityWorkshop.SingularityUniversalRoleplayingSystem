# StoryBuilder integration boundary

**Status:** Coordinated source and visitor handoff; end-to-end runtime exchange is not verified.

## Ownership

SURPS and StoryBuilder are complementary domain systems, not competing authorities.

| Concern | Owner |
|---|---|
| Shared roleplaying ontology, entity semantics, capabilities, attributes, behavior, interaction rules, MicroBundles, and book views | SURPS |
| Historical canon, claims, sources, chronology, continuity, campaign/adventure/quest records, scenes, participant choices, and manuscript composition | StoryBuilder |
| Portable Experience identity and runnable-world composition contract | Experiences |
| Artifact storage and admission | MicroBundleRepository and ingestion owners |
| Runtime assembly and execution | FSM_COS / FSM_Execution and selected host |
| Physical laws and simulation | Physics |
| Bounded narration companion | Hermit; cannot adjudicate rules or accept consequential outcomes |
| Trusted identity, authorization, persistence, and consequential commit | Relevant domain and trusted host |

A StoryBuilder character and a SURPS character/entity are distinct identity records. An integration must link them explicitly; it must not silently merge their identity namespaces or duplicate canonical rules.

StoryBuilder's local ExperienceDefinition is an authoring/design record, not the canonical portable Experience definition. SURPS does not own portable Experience identity, artifact admission, host execution, or narrative canon.

## Intended campaign handoff

1. StoryBuilder authors the world, history, places, cast, scenes, and campaign continuity.
2. The campaign declares whether it uses SURPS and selects applicable SURPS book views and domain MicroBundles.
3. Those selections resolve to canonical owner-maintained records with exact identity and revision provenance.
4. The Experiences contract identifies the portable Experience and required composition boundary.
5. MicroBundleRepository and ingestion owners admit and resolve artifacts; FSM_COS / FSM_Execution and the selected host assemble and execute required capabilities.
6. During play, the trusted host supplies participant-authorized projections. SURPS rules and domain providers govern the semantics and outcomes they own; StoryBuilder records campaign choices and accepted narrative consequences.
7. Accepted events can inform later scenes and continuity while remaining distinguishable from proposals, rumors, observer beliefs, and unresolved claims.

This is a target architecture, not a claim that all steps are connected end to end.

## First proving ground: The Missing Ledger

Use the canonical [CORE Spying sourcebook](books/core-spying.md) and [The Missing Ledger](experiences/missing-ledger/) as the first shared reference scenario.

The initial proof should remain narrow and traceable:

- StoryBuilder records campaign premise, cast, locations, and narrative continuity.
- The campaign references the exact CORE Spying book/view and source revision.
- A participant choice is recorded as a StoryBuilder campaign event.
- The record distinguishes authored scenario, SURPS rule source, participant action, adjudication, and accepted consequence.
- The portable Experience definition and composition boundary are referenced by their owning contract.
- The two Pages experiences cross-link visitors between the narrative archive and the roleplaying rules/scenario.

A source-backed cross-reference is useful integration progress. It is not evidence of live runtime exchange. Do not claim a shared live session, synchronized campaign state, or end-to-end composition until an executable test or running host proves it.

## Pages relationship

- [StoryBuilder — The Archive](https://trentbest.github.io/StoryBuilder/) introduces narrative authorship, world history, campaign continuity, and the creator journey.
- [SURPS — The Living Game](https://trentbest.github.io/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/) introduces roleplaying ontology, rules, sourcebooks, and playable demonstrations.

Each repository owns its own Pages artifact and deployment authorization. Static Pages are public presentation surfaces, not trusted runtime hosts. Neither site may ship referee-only facts, private workspace data, credentials, or secrets to the browser.

StoryBuilder's shared contracts are maintained in its [SURPS Integration Boundary](https://github.com/TrentBest/StoryBuilder/blob/development/docs/SURPS_INTEGRATION.md), [Ecosystem Narrative Charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md), [Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md), and [Repository Experience Roster](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_EXPERIENCE_ROSTER.md).

## Current implementation truth

SURPS currently provides an authoritative in-memory scene lifecycle, revision-checked interaction intents, observer-scoped projections, JSON-portable session snapshots, and an in-memory semantic event journal. StoryBuilder currently provides campaign records and participant-choice proposals in its authoring domain. The two runtime models are not yet connected by a verified adapter.

The next technical gate is a host-owned adapter that coordinates SURPS scene mutations, StoryBuilder campaign events, and durable persistence under explicit authorization and transaction semantics. SURPS must not absorb StoryBuilder's campaign ledger or the host's authentication, storage, or execution responsibilities.

## SURPS destination narrative handoff

The SURPS Pages destination is the **Singularity Games Shop**: a visitor enters a living library of worlds, discovers sourcebooks and domain-owned miniature/terrain assets, then brings selected material to a central tabletop. Its technical proof should be woven into the visitor journey rather than presented as a generic dashboard.

The next authored sequence should use StoryBuilder's shared cinematic grammar while keeping every claim owned by its source:
1. Arrival at the shop and its purpose: one underlying world model, multiple ways to play.
2. Reveal the shelves and explain that books are curated views over canonical domain MicroBundles.
3. Introduce the tabletop as the point where selected books and assets become a session composition.
4. Open a **Workshop Calibration** exhibit: ideal archery procedure → skill-conditioned variation → sourced physical outcomes → empirical distribution → candidate D6/polyhedral adapters. The exhibit must show provenance and visibly distinguish planned/synthetic examples from measured results.
5. Hand the visitor into the current browser shop/tabletop prototype, with a clear label that the walkable FPS and VR shop remain future gates.

SURPS owns the book, rule and calibration facts; StoryBuilder owns scene/beat treatment, fictional continuity and visitor handoff; Renderer/Visualize own presentation; Gestures and Physics own their respective sampled and measured data. The current [Workshop Calibration Pipeline](calibration-pipeline.md) and [Singularity Games Shop contract](singularity-games-shop-experience.md) are the source-backed implementation handoff. The Pages root now opens a full-viewport first-person WebGPU shop blockout with catalogue-driven book volumes, a local CORE Spying reader, and a proximity-targeted Creator Desk. The desk edits a separate local draft pinned to the CORE Spying book identity, saves only in the current browser tab, and exports Markdown; it is not a connected Hermit runtime or durable creator project. This is a walkable browser preview, not yet the complete Renderer/Visualize/Physics-backed Workshop runtime; the current tabletop staging action is only a request, and no durable inventory, campaign activation, or authoritative host is connected.

### Destination identity and authored-beat binding

The current StoryBuilder [Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md) is still marked proposed, and the [SURPS roster entry](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_EXPERIENCE_ROSTER.md) records a documented handoff rather than an accepted route binding. StoryBuilder has established the reusable [Authored Scene/Beat Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/AUTHORED_SCENE_BEAT_CONTRACT.md), [v1 schema](https://github.com/TrentBest/StoryBuilder/blob/development/contracts/authored-scene-beat.v1.schema.json), and [manifest exporter](https://github.com/TrentBest/StoryBuilder/blob/development/src/StoryBuilder.Core/Services/AuthoredSceneBeatManifestExporter.cs). Those are real authoring/export capabilities, but they do not themselves constitute the SURPS destination's authored records. The SURPS handoff still lacks StoryBuilder-issued canonical destination/place/scene/revision identities and an exported ordered authored-beat manifest for the Sourcebook Emporium. The next upstream step is to author and validate those records in StoryBuilder's canonical workspace, then export the selected scene revision with its exact source revision and manifest digest. Keep the canonical route unset; do not synthesize IDs or treat the five-beat technical outline above as StoryBuilder-authored canon. The shop-specific canonical destination and authored-beat handoff is tracked in the [StoryBuilder issue #21 coordination thread](https://github.com/TrentBest/StoryBuilder/issues/21). StoryBuilder issue #26 defines the shared diegetic Pages language; it is not the shop's canonical identity assignment. Once StoryBuilder supplies the declaration and beat manifest, SURPS can bind its source-backed proof assets to those exact authored identities without taking ownership of narrative continuity.

The opening should be silent by default, skippable/replayable, reduced-motion aware, keyboard accessible, and usable without sound. Do not invent a live shopkeeper, synchronized campaign, animated miniature runtime, measured archery odds, or public deployment status. Hermit's intended role in the shop is specified in [Hermit and the SURPS Creator Workbench](hermit-creator-workbench.md): a bounded creative companion for source-backed drafting, revision, review, and capture preparation. The current Pages preview does not yet host Hermit or a durable creator workspace; the local Creator Desk is a non-authoritative browser prototype.

## Governance

- Work on development; preserve master as the published state.
- Validate exact source revisions and retain provenance for all cross-repository claims.
- Do not merge, release, publish packages, deploy Pages, delete branches, force-push, or alter secrets without the appropriate explicit human authorization.
- A successful artifact build is not a deployment or runtime integration proof.
