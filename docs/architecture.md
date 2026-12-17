# SURPS Architecture

## Responsibility boundary

SURPS defines the roleplaying domain model: the concepts used to describe worlds, entities, capabilities, attributes, behavior, interactions, and narrative state. It should compose ecosystem capabilities rather than reimplement them.

### Domain concepts

- **World** — a coherent collection of environments, entities, rules, and histories.
- **Entity** — anything that can be described as participating in a world: a character, creature, object, organization, location, or abstract actor.
- **Capability** — something an entity can do or make possible.
- **Attribute** — a typed, meaningful property of an entity or environment.
- **Behavior** — a model of how an entity responds to state, perception, goals, rules, and context.
- **Interaction** — a relationship or event involving two or more entities or an entity and its environment.
- **Environment** — the circumstances and constraints in which entities exist and interact.
- **Narrative** — the interpretation and organization of events, intentions, consequences, and change.

These concepts remain an evolving domain vocabulary, but they are no longer only preliminary definitions: the repository now has concrete schemas and executable contracts for MicroBundles, rulebook views, scene entities and interactions, maps and nested Experiences, sourcebook composition, calibration studies, and provenance-bearing projections. The vocabulary is intentionally broader than any one schema; each bounded contract defines the validated shape and authority for its own concern. A concept being represented in a schema does not by itself imply that every runtime, persistence, federation, or provider integration is complete.

## Ecosystem boundaries

| Concern | Owning ecosystem |
|---|---|
| State and transitions | FSM_API |
| Physical laws and simulation | Physics |
| Grammar and structured terminology | GrammarAi |
| Communication protocols | ProtocolAi |
| Visual presentation and SVG | GUI / GUI.SVG |
| Narrative construction | StoryBuilder |
| Underground environment | FSM_Dungeon |
| Experience composition | FSM_COS |
| Runtime execution | FSM_Execution |
| Structured world data | DataWarehouse |
| CI workflow contracts and exact-commit evidence | CiAi |

SURPS consumes and composes these capabilities. It must not become a second physics engine, runtime, GUI framework, or dungeon implementation. CiAi is an engineering-governance capability around the repository's build and evidence lifecycle; it is not an in-world ontology provider and must not define inhabitant behavior.

### Cross-repository content and Experience flow

SURPS is not the sole producer of its content. **raWWar both produces SURPS content and consumes SURPS content**, while owning and delivering its own Experience. The relationship is therefore bidirectional for content and downstream for Experience consumption:

- raWWar-authored SURPS material is admitted and validated against SURPS-owned identity, schema, provenance, and composition contracts before it can become canonical.
- raWWar consumes versioned SURPS content to build and validate its Experience.
- SURPS content changes can trigger raWWar compatibility, integration, and Experience-level CI.
- raWWar content contributions can trigger SURPS admission and validation, followed by consumer revalidation against the accepted revision.

CiAi's Autonomous Development Pipeline must coordinate this as a cross-repository dependency graph with exact revision provenance—not a simplistic one-way build order. SURPS owns canonical roleplaying content semantics; raWWar owns its Experience and its runtime/presentation. The ADP orchestrates the hand-offs and CI evidence without collapsing those ownership boundaries.

## SURPS as a System Experience

SURPS is itself a first-class Experience: a versioned composition request that selects the SURPS MicroBundles and external capabilities required by the roleplaying system. FSM_COS assembles that request through portable MicroBundle identities and exact revisions; it is not a recursive bootstrap because FSM_COS and the host are the composition machinery. See [SURPS and Lightweight Experience Composition](experience-composition.md).

A quest, mission, adventure, or campaign is a lightweight scenario Experience. It consumes SURPS and selects only the books/views and additional MicroBundles it needs. It does not duplicate the SURPS system or own canonical shared roleplaying records. A book-selection document remains separate from the portable FSM_COS composition manifest.

A host may make SURPS optional for a scenario. When disabled, that scenario need not discover SURPS books or rule dependencies; FSM_API, FSM_COS, and FSM_Execution remain independently usable. When enabled, the scenario declares its SURPS dependency and selected book views. This host choice does not replace the SURPS System Experience or its own manifest.

## Maps and nested Experiences

Maps have stable SURPS identities and retain their own detailed features and coordinate spaces. A parent map may host a child map through a separate link whose placement describes only the child's representation on the parent surface. HostedMapGraph validates references and rejects recursive nesting; the parent projection retains the child map ID so a host can enter or inspect the full child Experience. See [Nested Map Experiences](nested-map-experiences.md) for the implemented contract and its limits.

## Interactive tabletop scene authority

SceneSession is the in-memory authority for revisioned scene entities, observer-scoped projections, and adjudicated interaction intents. The implemented object lifecycle supports take/place transitions and open/close/paired-page-turn state for books. MiniatureCatalog groups reusable miniature types into bins; MapMiniatureBoard creates stable instances and places them in map-local coordinates, including independently identified nested maps. The host adjudicates scene actions against an expected revision; renderers consume projections and never mutate the aggregate. These contracts remain separate from purchase entitlement, durable storage, transport, terrain snapping, and physical input. See [Interactive tabletop object lifecycle](interactive-tabletop-lifecycle.md).

## Ontology, microbundles, and books

Ontology is the organizing authority: concepts, entities, attributes, capabilities, relationships, constraints, behaviors, events, and consequences are identified and related as structured knowledge. A rulebook is not the authority that creates those facts. It is a curated view over them.

A **microbundle** is a composable, independently identified unit of knowledge and/or capability. It may contribute ontology terms, typed records, relationships, behavior definitions, procedures, media, provider contracts, executable capabilities, or dependencies. Ownership stays with the domain that knows the truth. A microbundle may be reused by many books and experiences.

A **rulebook** is a collection and presentation of selected microbundles. Its descriptor declares identity, scope, selection criteria, ordering/grouping, applicability, composition relationships, LOD, and publication metadata. The book view can render the same underlying data as player guidance, GM/Workshop inspection, tabletop procedures, digital reference, diagrams, and navigable prose. Those are projections/adapters, not duplicate truths.

Consequently, one ontology item may appear in several books, and one book may draw from many repositories. A book does not own, copy, or redefine a domain merely because it presents that domain. SURPS owns shared ontology semantics and composition conventions; each domain repository remains authoritative for its domain data and implementation. FSM_COS composes selected microbundles into an experience; FSM_Execution executes that experience. See [SURPS Rulebooks and Domain Microbundles](rulebooks.html).

## Workshop calibration and tabletop adapters

SURPS owns the statistical-to-dice translation and its provenance, while Gestures owns skill-conditioned procedure sampling and Physics owns authoritative physical outcomes in SI units. Calibration is an authoring-time derivation; a tabletop adapter is a compressed projection of the same behavior model, not a second source of truth. The versioned study contract, evidence requirements, error metrics, and first archery vertical slice are defined in [Workshop Calibration Pipeline](calibration-pipeline.md). A schema-valid planned study is not a measured result.

## First integration case: dungeon inhabitants

A dungeon owns its underground environment: spatial structure, environmental conditions, and domain-specific phenomena. It should not own a bespoke intelligence system for every inhabitant.

SURPS supplies the shared ontology through which inhabitants can be described. Their behavior can be authored from reusable roles, capabilities, motivations, states, and interactions. Physics governs physical consequences; the runtime executes the composed experience.

## Design principles

1. Keep ontology separate from implementation.
2. Prefer reusable descriptions over setting-specific hardcoding.
3. Make rules explicit, inspectable, and testable.
4. Preserve provenance: books, diagrams, examples, and implementations should agree.
5. Treat living illustrations as executable explanations, not decoration.
6. Establish contracts from real use cases before proliferating abstractions.

## Implementation maturity and next evolution

The repository has moved beyond vocabulary definition into several executable vertical slices:

1. **Canonical content and views:** MicroBundle descriptors and content envelopes, local registries, audience-specific rulebook views, deterministic record resolution, and provenance-bearing projections are implemented. Cross-repository record federation, global collision detection, semantic dependency/version-range resolution, and runtime execution remain separate gates.
2. **Provider discovery:** a pinned external-provider registry validates selected Physics-owned manifests without copying their domain records into SURPS. This is metadata discovery, not a general federated content loader or proof that a provider can execute in a host.
3. **Interactive tabletop state:** the in-memory `SceneSession` owns revision-checked object lifecycle and adjudicated interaction intents, observer-scoped projections, portable snapshots, and a semantic event journal. Durable persistence, transport, purchase entitlement, terrain snapping, and physical input remain host/domain integrations.
4. **Maps and Experiences:** stable map identities and validated nested-map relationships support parent-surface links to detailed child maps. Full spatial hosting and runtime composition remain responsibilities of the relevant Experience and execution domains.
5. **Calibration and adapters:** SURPS validates study provenance, analyzes supplied outcome distributions, enumerates explicit dice candidates, and ingests source-pinned Physics projectile records. Production sampling, the missing Gestures release/aim channels, real multi-trial physical evidence, and approved calibrated sourcebook output remain outstanding.
6. **Living publication:** sourcebook views, diagrams, interactive prototypes, and Pages artifacts expose the domain. Their maturity labels must distinguish executable behavior, generated artifacts, synthetic fixtures, conceptual presentation, and future immersive-host work.

The next evolution should deepen these existing contracts against real provider and host evidence, then extend federation and runtime composition without moving ownership out of the domain repositories. New schemas, packages, and adapters should be introduced only where an executable use case demonstrates a real boundary.

## Development evidence and CiAi

GitHub Actions remains the authoritative build and documentation execution environment. SURPS is developed through one grouped [Autonomous Development Pipeline](surps-adp.md), with CiAi coordinating related content tasks, shared context, dependency ordering, and validation across the SURPS content graph. SURPS remains the domain authority; CiAi supplies orchestration and exact-commit evidence. The read-only [exact-commit evidence workflow](../.github/workflows/ciai-evidence.yml) is only the CI evidence lane, not the whole ADP. Bounded ADP write operations require task-scoped host authorization; successful onboarding or green CI is not permission to mutate, merge, publish, release, or deploy.


## Gauntlet integration

[Gauntlet](https://github.com/TrentBest/TheSingularityWorkshop.Gauntlet) is the evidence-producing proving ground for integrated SURPS experiences. Gauntlet owns campaigns, probes, invariant checks, findings, deterministic evaluation, and provenance-bound reports. SURPS supplies explicit rulebook/profile/LOD composition; participating domains supply their own rules and providers; FSM_COS composes the runtime; CiAi remains authoritative for exact-CI evidence correlation and gate policy. The first SURPS integration is tracked in [Gauntlet issue #6](https://github.com/TrentBest/TheSingularityWorkshop.Gauntlet/issues/6).

<!-- THE SINGULARITY WORKSHOP FOOTER -->
<p align="center"><img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop avatar" width="200" /></p>
