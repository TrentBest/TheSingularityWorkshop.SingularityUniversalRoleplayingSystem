# StoryBuilder integration

**Status:** Coordinated architecture and visitor handoff; end-to-end runtime integration is not yet verified.

## The complementary responsibilities

SURPS and StoryBuilder solve different parts of the same problem.

- **SURPS owns roleplaying meaning:** shared ontology, entity and character semantics, attributes, capabilities, behavior, interactions, rules, MicroBundle identities, sourcebook views, and LOD.
- **StoryBuilder owns narrative continuity:** worlds as authored settings, historical claims, sources, chronology, characters as story records, places, institutions, scenes, campaigns, participant choices, manuscripts, and continuity decisions.
- **Experiences owns portable Experience identity/definition and the runnable-world composition boundary.** A StoryBuilder `ExperienceDefinition` is a local design record for building an Experience or tool; it is not a substitute for the canonical portable Experience contract.
- **MicroBundleRepository and the ingestion/admission owners** retain artifact storage, identity/revision admission, and repository-level composition responsibilities.
- **FSM_COS / FSM_Execution and the selected host** provide the composition/execution machinery and run the assembled capability graph. These implementation layers do not become the authority for authored narrative or roleplaying rules.
- **Hermit** may provide bounded companion or GM-like narration, but it is not the campaign adjudicator and cannot silently accept consequential outcomes.
- **Domain and host owners** retain authority over world facts, authorization, persistence, and consequential outcomes. Physics owns physical behavior; an environment repository owns its environment; neither is reimplemented inside SURPS or StoryBuilder.

StoryBuilder should reference SURPS definitions and selected book views. It must not copy canonical SURPS records into a second authority. SURPS may consume StoryBuilder-authored scenario context, but it must not take ownership of StoryBuilder canon or campaign history.

## Campaign relationship

A StoryBuilder campaign can describe its premise, participants, history, locations, scenes, and persistent narrative consequences. When that campaign uses SURPS, it should declare the applicable SURPS sourcebook views and MicroBundles by stable identity and exact revision. The portable Experience identity and composition requirements belong to the Experiences contract, not to a parallel StoryBuilder or SURPS manifest.

The intended handoff is:

1. StoryBuilder authors the campaign and its narrative records.
2. The campaign selects the SURPS books/views and domain content relevant to play.
3. SURPS resolves those views to canonical MicroBundle-owned records with provenance.
4. An Experiences definition identifies the portable Experience and its required composition boundary.
5. MicroBundleRepository admits and resolves the referenced artifacts; FSM_COS / FSM_Execution and the selected host assemble and execute the required capabilities.
6. The host presents an authorized view and carries semantic participant intent to the owning rule/provider boundaries.
7. StoryBuilder records participant choices and accepted narrative consequences without becoming the rules evaluator or runtime.

This is an architectural target, not a claim that the full exchange is implemented.

## First shared example: CORE Spying / The Missing Ledger

SURPS already publishes the [CORE Spying sourcebook](books/core-spying.md), the [Missing Ledger scenario](experiences/missing-ledger/), and the [MicroBundle and rulebook-view contract](microbundles-and-views.md).

These make a useful first proving ground. StoryBuilder can own the campaign's broader history, cast, locations, and continuity while referencing the exact SURPS book/view and revision used for roleplaying procedures. The first step should be a traceable source reference and a StoryBuilder campaign event linked to a participant choice—not a new parallel rulebook or a speculative runtime bridge.

## What exists and what remains

**Implemented in SURPS:** the CORE Spying MicroBundle pilot, player and game-master views, a provenance-bearing JSON projection, the tabletop playtest module, and the Missing Ledger scenario.

**Implemented in StoryBuilder:** character and place authoring, scene composition, campaign records, participant-choice proposals, continuity review, manuscript/publication records, and local workspace persistence.

**Not yet verified:** federated StoryBuilder/SURPS record resolution, a portable Experience composition manifest connecting both repositories, an end-to-end host/runtime handoff, and campaign persistence that consumes live SURPS outcomes. The SURPS Experience composition documentation and StoryBuilder's integration boundary both describe these as work to be proven rather than completed integrations.

## Public destination relationship

- [StoryBuilder Pages — The Archive](https://trentbest.github.io/StoryBuilder/) is the narrative entrance: worlds, histories, authorship, campaigns, and continuity.
- [SURPS Pages — The Living Game](https://trentbest.github.io/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/) is the roleplaying entrance: rules, sourcebooks, characters, and playable scenarios.

The two sites should feel like connected destinations in the Workshop, not copies of each other. Each remains independently owned, built, and published by its own repository. Static Pages links establish discoverability only; they do not establish runtime integration or authorize deployment. Both repositories use the same pinned CiAi artifact deployer and require an explicit manual dispatch on `development` with `deploy=true`; ordinary pushes and pull requests build and validate but do not publish. The build job has read-only repository permissions; Pages write/OIDC permissions belong only to the deploy job. This integration proposal does not authorize a merge, release, or deployment.

## Related material

- [SURPS MicroBundles and rulebook views](microbundles-and-views.md)
- [SURPS Experience composition](experience-composition.md)
- [Immersive scene Experiences](immersive-scene-experiences.md)
- [StoryBuilder integration contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/SURPS_INTEGRATION.md)
- [StoryBuilder ecosystem narrative charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md)
