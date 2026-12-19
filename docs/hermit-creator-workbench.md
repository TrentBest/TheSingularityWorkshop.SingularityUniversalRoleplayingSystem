# Hermit and the SURPS Creator Workbench

**Status:** domain contract plus a local Creator Desk prototype; an integrated Hermit runtime/workbench is not yet implemented.

## Purpose

The Singularity Games Shop is also a creative Workshop. Hermit should be able to inhabit this environment as a bounded creative companion and use its source material, tabletop, and authoring stations to help produce SURPS content. The visitor experience and the creator workflow belong in the same place: a sourcebook can be inspected at a shelf, carried to a work surface, annotated, transformed into a draft, reviewed, and prepared for a later publication handoff.

This is not a claim that the current Pages preview already hosts Hermit. The first-person WebGPU scene now includes a physical Creator Desk with a source-pinned local draft editor. It can save a draft in the current browser tab and export Markdown. It has no connected Hermit process, authenticated creator identity, durable CreatorNetwork project, rights service, or publication adapter.

## Existing Hermit authoring capabilities to reuse

Hermit already has SURPS-specific authoring modules; SURPS should integrate those contracts rather than duplicate their validators or creator journal:

- [Hermit SURPS adventure authoring](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/docs/SURPS_ADVENTURE_AUTHORING.md) documents `createHermitSurpsAdventureWorkflow` in `src/surps-adventure.js`. The host supplies `generateText`, cancellation/stage callbacks, optional research/environment adapters, and host-owned draft metadata. The workflow validates a bounded campaign proposal and creates an unpublished creator draft with the existing provenance path.
- [Hermit SURPS quest authoring](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/docs/SURPS_QUEST_AUTHORING.md) documents `createSurpsQuestDraft` in `src/surps-quest.js`. It validates a quest against an exact campaign snapshot plus host-supplied campaign ID, revision ID, and SHA-256 digest. It does not create canonical StoryBuilder IDs or resolve game rules.
- [Hermit's creator workflow](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/docs/CREATOR_WORKFLOW.md) and [creator workbench](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/creator-workbench.html) already provide immutable draft revisions, source references, review records, journal import/export, and a CreatorNetwork handoff boundary. The static workbench is a local editor; it does not itself provide a live model provider or durable authenticated storage.
- Hermit's generic content-production journal and production-to-draft projection preserve model/tool/source evidence where a trusted host supplies it. Those records should remain Hermit-owned; SURPS should pin references and validate roleplaying-specific inputs.

The intended SURPS host integration is therefore: pin the selected book/rule/campaign snapshot and digest; call Hermit's adventure workflow through a host-supplied model adapter; validate a quest against that exact campaign revision; return an unpublished creator draft/revision to the Creator Desk; then require human review and rights declaration before any CreatorNetwork handoff. StoryBuilder receives accepted narrative proposals and assigns canonical scene/beat identities. A browser page must never hold provider credentials or invoke a privileged model adapter directly.

**Current gap:** these Hermit modules are implemented in the Hermit repository, but SURPS Pages does not yet embed the Hermit workbench or call the host-supplied workflow. The local Creator Desk remains a deliberately limited drafting/export prototype.

## Ownership and authority

| Concern | Owner |
|---|---|
| SURPS rules, ontology, sourcebook identity, book views, session composition and game semantics | SURPS and the relevant domain repositories |
| World canon, places, characters as narrative records, scenes, beats, continuity and accepted story events | StoryBuilder |
| Hermit's bounded narration and creative assistance | Hermit, under explicit host permissions |
| Human-facing semantic interaction | FSM_UserIO / GUI and the host |
| Rendering, scene projection and spatial presentation | Renderer / Visualize / host |
| Creator project, revision, media reference, rights declaration and publication delivery | CreatorNetwork under its actual contracts |
| Authentication, authorization, durable persistence and consequential commits | Trusted host and owning domains |

Hermit is a collaborator, not an authority substitute. It may propose, draft, explain, summarize, annotate, generate alternatives, and help prepare capture scripts. It must not silently change canonical SURPS rules, promote StoryBuilder proposals into canon, adjudicate a game outcome, grant itself permissions, or publish on a creator's behalf.

## Creator journey

1. **Discover** — Hermit and the human creator can inspect available sourcebooks, catalog entries, scenarios, maps, and approved assets. Every item retains its owner, canonical identity, revision, and source.
2. **Study** — open a book at a shelf or reading station. Hermit can summarize or answer questions against the selected source revision; responses retain citations to that source and are distinguishable from the source itself.
3. **Compose** — bring selected material to a creator work surface. A project records its purpose, selected sources, exact revisions, draft assets, and proposed changes. Drafts never overwrite sourcebooks or canonical StoryBuilder records.
4. **Revise** — the human and Hermit can iterate on text, scene outlines, rules explanations, maps, character concepts, and tutorial/capture plans. Every revision is attributable and reviewable.
5. **Review** — validate SURPS rule references and schemas; verify StoryBuilder scene/beat references; inspect asset provenance, rights declarations, and missing permissions. Unknown or conflicting references fail closed.
6. **Stage** — prepare an exportable creator-project revision and a review packet. Mark each item as draft, reviewed, rights-pending, or ready for handoff. “Ready” is not the same as published.
7. **Publish handoff** — CreatorNetwork may receive an explicitly approved project revision through its supported project/content contracts. SURPS does not invent a CreatorNetwork API or treat a delivery URI as proof of ownership or permission.

## In-world stations

The target shop layout should grow beyond the current book shelves and central table:

- **Sourcebook stacks:** inspect canonical books and audience-specific views.
- **Campaign/tabletop table:** compose the books and assets selected for a particular play session. Session selection remains separate from purchase or ownership.
- **Creator desk:** open or create a project, select source revisions, draft and revise material, and review provenance.
- **Capture bay:** prepare tutorial scripts, shot/scene lists, narration text, and capture checklists. Actual screen/audio capture remains a host capability and must be explicitly authorized.
- **Rights and provenance cabinet:** inspect attribution, license declarations, restrictions, and unresolved rights questions before export.
- **Publication hatch:** prepare a CreatorNetwork handoff only after human approval and contract validation.

The Creator Desk is now present as a local prototype station. The sourcebook stacks and reader are present. The campaign/tabletop station still records a staging request only; the capture bay, rights/provenance cabinet, and publication hatch remain design targets, not implemented stations.

## Project and provenance invariants

- A project pins the exact sourcebook, scene, asset, and dependency revisions it used.
- A generated draft is a derivative proposal with its own identity and revision; it is not a mutation of its source.
- Hermit's output is labelled as generated assistance and retains the prompt/context and source references needed for review where the host supports that record.
- A StoryBuilder scene/beat manifest is read-only input. Preserve scene ID, revision ID, beat IDs, order, and the exact exported bytes/digest. Do not mint replacement narrative IDs.
- A rights declaration is provenance metadata, not legal advice or an automatic license grant. Unspecified, restricted, or review-required assets cannot be treated as cleared for redistribution.
- A creator's approval is explicit and scoped to an exact project revision and intended destination.
- Preview, save, export, and publish are distinct operations. A successful local preview is not a durable save or publication.
- Hermit may recommend a rule interpretation or content change, but the owning domain and trusted host decide whether it is valid and accepted.

## Implementation sequence

1. Define the portable creator-project and revision contract using existing CreatorNetwork contracts where they fit; do not duplicate them in SURPS.
2. Add a SURPS-owned source-selection manifest that pins book/view and rule dependencies without copying source content.
3. Add a local, explicitly non-authoritative creator-desk prototype with draft/revision state and source citations.
4. Integrate FSM_UserIO semantic intents for navigation, selection, annotation, save proposal, and review. Raw browser keys remain an adapter, not the domain interaction model.
5. Add a host-mediated Hermit adapter with capability-scoped permissions, provenance, and explicit human review gates.
6. Add StoryBuilder authored-scene/beat manifest ingestion as a read-only, exact-revision input.
7. Add CreatorNetwork export only after its real connected contracts and rights/provenance requirements are verified.
8. Test stale source revisions, missing rights, duplicate export attempts, denied permissions, prompt injection in source content, and attempted canonical mutation.

## Current evidence

- The first-person Pages entry and WebGPU shop blockout are implemented. The exact Pages artifact build and CiAi evidence workflow passed at `be76c762bdcc29ebfb2ed455baab70d8c325d3ae`; the Pages deploy job was skipped.
- The catalogue drives book volumes; CORE Spying has a local sourcebook reader.
- The Creator Desk is a physical, proximity-targeted station. It accepts CORE Spying as its current source-pinned input, edits a separate local draft, saves only to tab-scoped `sessionStorage`, and exports Markdown with an explicit non-canonical/not-published notice.
- The separate [SURPS × FSM_UserIO semantic interaction proof](../samples/SurpsUserIoInteractionProof/README.md) demonstrates the real development-source envelope flowing through a host adapter into `SceneSession` proposals and adjudication. The browser FPS page is not yet wired to that .NET adapter; the host owns proximity, identity, and authorization.
- The tabletop interaction currently records a staging request only. It does not place a book into a persistent tabletop inventory or activate a campaign.
- Hermit integration, authenticated creator identity, durable CreatorNetwork projects/revisions, capture, rights clearance, and publication delivery are not implemented. The local desk is not a trusted authoring host.
- See [StoryBuilder integration](storybuilder-integration.md), [shop experience contract](singularity-games-shop-experience.md), [book contribution contract](book-contribution-contract.md), and [experience composition](experience-composition.md).

## Governance

Implement on `development`. Do not change `master`, publish NuGet, merge/delete branches, or deploy Pages without the applicable explicit authorization. Static Pages and local browser state are not trusted authoring or persistence hosts.
