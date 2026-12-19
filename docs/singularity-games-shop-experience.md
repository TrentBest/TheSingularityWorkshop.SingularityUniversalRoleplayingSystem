# Singularity Games Shop — immersive destination contract

**Status:** the Pages front door now opens as a full-viewport first-person shop entry, loading the experimental WebGPU walk-through behind a diegetic arrival screen. The underlying walk-through remains a greybox preview, not yet the authoritative Renderer/Visualize/SceneSession host. Its renderer-independent browser navigation model is covered by Node tests, but is not yet connected to FSM_UserIO or a trusted host; see the [first-person navigation boundary](first-person-navigation-boundary.md). It now includes catalogue-driven book volumes, the local CORE Spying reader, and a source-pinned Creator Desk prototype; the illustrated catalogue remains available as a secondary domain workspace.
**Domain owner:** SURPS for book identity, registered sourcebook content, session composition, and roleplaying semantics.
**Narrative coordinator:** StoryBuilder.
**Presentation owners:** GUI, Renderer, and Visualize.
**Input / embodiment owners:** FSM_UserIO, Gestures, and the selected trusted host.
**Future venue target:** MyVR, subject to its supported host and device contracts.

## North star

The participant should arrive in the **Singularity Games Shop** as a person entering a place, not as a visitor opening a product grid. The Pages root now makes that first-person view the default destination: a full-viewport shop scene with a diegetic arrival threshold, rather than a conventional catalogue landing page. The intended flagship is a first-person view positioned just inside the shop entrance. The participant can orient themselves, see the shop floor, approach shelves and display cases, inspect individual objects, and discover a central tabletop area.

The shop presents digital content as meaningful in-world objects:
- Authored SURPS books appear as books on shelves, with stable book identity, edition, authorship, and source provenance.
- Digital miniatures appear as physical-feeling miniature figures in display cabinets or organized bins. Their canonical identities, geometry, variants, and rights remain owned by the contributing domain.
- Terrain kits appear as curated collections of compatible digital components: floors, walls, doors, stairs, scatter, fixtures, and other authored pieces. A kit describes its composition and compatibility; it is not just a decorative shelf mesh.
- Maps, boards, cards, dice, and other tabletop resources may be displayed when their owning domains provide real catalogue identities and assets.
- The central table is the transition from discovery to play: selected books, miniatures, terrain, and maps can be assembled into a tabletop/session composition using the canonical SURPS contracts.

The in-world object is a presentation of a digital asset or entitlement. It must not imply that a physical item has been manufactured, shipped, or delivered.

## Hermit-assisted content creation

The shop is also the discovery and eventual publication home for SURPS-related creative work: quests, adventures, campaigns, characters, scenarios, and supporting source material. Hermit is intended to help create this material, not to become a second SURPS rules engine or a second narrative authority.

The first authoring vertical slice is deliberately ordered:

1. **Quest draft.** Hermit proposes a self-contained premise, player-facing hook, objective, stakes, participants, choices, completion/failure/withdrawal conditions, selected SURPS book views, exact MicroBundle/rule revisions, and separated player/referee projections.
2. **Adventure composition.** Accepted quests and additional authored scenes compose into a playable adventure. Branching and convergence reference canonical records rather than copying or renaming them.
3. **Campaign composition.** An adventure becomes an installment in a continuing campaign with chronology, continuity requirements, open threads, and provenance-bound consequence proposals.

The authoring lifecycle is **draft → preview → revise → submit for owner acceptance → accepted canonical content**. Hermit may use accepted content in play, but a generated draft, conversational response, or local preview is not canon and does not commit campaign state.

Authority remains explicit:
- **Hermit** proposes, drafts, revises, and assembles candidate creative material using approved specialist capabilities.
- **SURPS** supplies the roleplaying ontology, rules, sourcebook/book-view identities, MicroBundle semantics, and adjudication contracts.
- **StoryBuilder** assigns canonical quest/adventure/campaign/character/place/scene identities and owns chronology, choices, continuity, and accepted narrative consequences.
- **Gauntlet** can provide deterministic conformance and adversarial evidence for accepted rule/content combinations; it does not author canon.
- **CreatorNetwork** owns creator projects, revisions, finalized asset intake, provenance, and publication/distribution when a work is ready to publish.

The creator-station expansion, provenance gates, and bounded Hermit permissions are detailed in the [Hermit Creator Workbench contract](hermit-creator-workbench.md). The first Creator Desk prototype is a browser-tab-local draft editor with Markdown export; it is not a Hermit connection, durable project, rights clearance, or CreatorNetwork publication. The first quest-to-campaign work item is tracked in [SURPS issue #21](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/21). Until the authoring workflow is connected end-to-end, the shop may explain and link this pipeline but must label it as in progress; it must not imply that Hermit can already submit or publish canonical campaigns from this page.

## Participant journey

1. **Arrival and orientation.** Start just inside the entrance. Give the participant a clear view toward the book walls, miniature displays, terrain collections, and central table. The shop's identity and its wayfinding should be diegetic, not a conventional landing-page hero.
2. **Browse by approaching.** Shelves and display cases are spatial destinations. Approach an item, focus it, and request an inspection. Do not replace the scene with a scrolling catalogue as the primary experience.
3. **Inspect the actual content.** Show the item's canonical identity, owner, edition/variant, descriptive content, compatibility, availability, and relevant provenance. Distinguish available, planned, preview, and unavailable content.
4. **Collect a selection.** Selected items enter a participant's basket, carried collection, or tabletop staging area. Selection must not mutate canonical catalogue identity, stock, ownership, or campaign state.
5. **Compose at the table.** Bring books, miniatures, terrain kits, and maps into a tabletop composition. Validate compatibility and preserve stable identities as pieces are placed, moved, nested, or removed.
6. **Enter play.** Explicitly compose the chosen books/rules into a campaign or session. Purchase/entitlement and active rule selection remain independent.
7. **Optional simulated exchange.** Only after the host and Economy contracts are ready, offer an in-world simulated transaction using fictional value. It is not real payment or physical fulfillment.

## Product and asset model

The shop must be a view over canonical domain records, not an authority that invents products from meshes.

A displayed item should resolve to:
- a stable product or content identity;
- its owning repository/domain and source revision;
- a content kind and typed composition;
- edition/variant and compatibility metadata where applicable;
- publication/availability state;
- one or more presentation asset references with provenance and rights;
- optional capabilities such as digital placement, campaign use, or export.

A shelf slot, display case, bin, table placement, and rendered mesh are projections/instances. None of them creates product identity, availability, ownership, or rights.

### Books

SURPS owns sourcebook identity, registration, reader semantics, and campaign-selection meaning. The canonical rulebook backlog remains the book identity authority. The current shop can browse the generated book projection and stage up to eight selected catalogue volumes as visible local 3D instances on the central tabletop. The staging action rebuilds the scene geometry from the same catalogue-backed identities; it is a presentation-only local arrangement, not a durable basket, inventory mutation, ownership grant, campaign selection, or cross-session tabletop composition. Miniature and terrain stock remain absent until their owning domains provide canonical identities, assets, compatibility, and rights.

### Miniatures

Miniatures are intended as digital game assets first. Each miniature needs an owning domain, stable identity, model/geometry reference, scale/variant metadata, rights/provenance, and supported placement semantics before it appears as available stock. Do not fabricate miniature catalogue entries from placeholder art.

### Terrain kits and component assemblies

A terrain kit is a composable digital collection, not a one-off static model. Its manifest should identify its component parts, quantities, attachment/connection rules, supported configurations, and any dependencies. Players should be able to assemble compatible pieces into a digital tabletop environment and use that environment in our games.

The shop may eventually present complete kits, individual components, themed collections, and expansion packs, but each must resolve to canonical content identities and truthful availability. The assembly editor/runtime belongs to its owning experience and spatial domains; SURPS defines only the roleplaying/session composition boundary.

## Creator-authored artwork, painting, and asset reuse

A book, miniature, terrain piece, or scene should be able to use creator-authored visual assets without SURPS owning the drawing, sculpting, painting, or rendering tools. A creator should be able to paint a book cover or illustration, paint a miniature or terrain surface, and reuse the resulting rights-cleared asset wherever its canonical content identity is referenced.

The intended composition reuses existing Workshop capabilities:

- **CreatorNetwork** owns creator projects, authored revisions, asset intake, provenance, attribution, licensing, and publication/distribution. A cover or miniature paint job remains a creator-owned artifact until it is accepted and published through the appropriate workflow.
- **Experiences** owns the artist's authored stroke path, intent, and editable history.
- **Physics** owns the supported brush/contact/material-transfer model and its physical observations. Its existing `BrushDepositionObservation` is a deterministic, provenance-bearing mass-accounting contract—not a complete paint-transfer solver. It records material mixture, substrate-local coordinates, brush inventory change, and evidence/source validity; it explicitly does not infer spreading, film thickness, absorption, evaporation, or drying. Do not present those effects as physically simulated until the owning Physics models support them.
- **Visualize** owns retained surface updates and image payloads; **Renderer** owns their presentation. SURPS consumes the resulting approved asset references and does not create a parallel painting canvas or pixel pipeline.
- **SURPS** owns only the relationship between the asset and the book/miniature/terrain/scene content that uses it: stable identity, revision, role (cover, illustration, miniature finish, terrain finish, scene art), compatibility, rights reference, and provenance.

The same painting capability should serve multiple substrates and content kinds. A brush stroke is authored input; a Physics result is a model-backed transfer observation; a Visualize surface is a retained presentation artifact; a CreatorNetwork publication is a rights/provenance-governed deliverable. Those are related records, not interchangeable claims.

### Existing creator contracts to consume

The Painter's Studio is tracked in Experiences issue [#75](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/75), and its [portable Painter's Studio contract](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/experiences/VisualArts/PAINTER_STUDIO.md) is now backed by an implemented semantic model on Experiences `development`: [`PaintingCanvas` and `PaintingStroke`](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/src/VisualArts/PaintingModel.cs), [`PaintingDocument`](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/src/VisualArts/PaintingDocument.cs), [`PaintingPointerAdapter`](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/src/VisualArts/PaintingPointerAdapter.cs), and a deterministic CPU reference [`PaintingRasterizer`](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/src/VisualArts/PaintingRasterizer.cs). The document supports canonical JSON save/reopen and undo/redo; the pointer adapter captures canvas-local mouse/pen/touch samples; the rasterizer interpolates circular brush stamps and source-over composites RGBA8 sRGB output. This is an artistic reference kernel, not a physical pigment solver. The non-VR authoring surface, Renderer/Visualize integration, and Quest hardware validation remain outstanding. SURPS should consume Experiences-owned canvas/stroke/work identity and history; it must not copy this into a parallel SURPS editor.

CreatorNetwork already exposes the provider-neutral pieces needed to reference creator output: [`ContentReference`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/src/CreatorNetwork.Contracts/ContentReference.cs) separates resource identity, media type, version, digest, and optional untrusted delivery hint; [`MediaAssetDescriptor`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/src/CreatorNetwork.Contracts/MediaAssetDescriptor.cs) records finalized asset identity, byte length, and SHA-256; [`CreatorProjectRevision`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/src/CreatorNetwork.Contracts/CreatorProjectRevision.cs) carries project revision and declared edit lineage; and [`ProvenanceRecord`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/src/CreatorNetwork.Contracts/ProvenanceRecord.cs) records asserted artifact derivation. Its [`RightsDeclaration`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/src/CreatorNetwork.Contracts/RightsDeclaration.cs) scopes explicitly granted actions to an exact resource. These declarations are not, by themselves, proof of authorship, legal permission, or host authorization.

Accordingly, SURPS should bind a published artifact by exact resource identity/version/digest and retain the relevant rights and provenance references. A delivery URI is a location hint, never the asset's identity or permission. Before using artwork as a cover, embedding it in a scene, redistributing it, or handing a model to a manufacturing path, the consuming workflow must check the specific rights it needs; it must not infer a blanket licence from a creator's publication. The CreatorNetwork contracts do not themselves provide model parsing, physical validation, a slicer, or printer fulfilment.


## Optional 3D-printing capability

3D printing is an optional downstream use of suitable models—not the shop's pitch, required workflow, or primary measure of success.
- The primary promise is: discover digital models, assemble digital terrain and miniatures, and play with them in the Workshop's own technology.
- Where the asset owner permits it, a model may expose a clearly secondary downloadable/exportable print-ready representation.
- Print export must preserve the model's licence, attribution, source revision, and any restrictions. A preview mesh is not automatically a printable manufacturing asset.
- The shop must never imply that printing, manufacturing, shipping, or physical fulfillment is included.
- Assets that are not printable remain first-class digital content. No product is excluded merely because it has no print export.

Avoid framing the experience as “design a dungeon and 3D print it.” The framing is “build and play in your digital worlds”; optional printing is an additional capability for assets whose owners explicitly support it.

## MyVR and host portability

The scene and content contracts should be host-neutral so the same shop identities and tabletop composition can be presented by a browser first-person host and, when supported, MyVR. Do not make SURPS depend on a specific headset, controller, hand-tracking API, or renderer.

**MyVR readiness dependency:** MyVR's current Quest 2 Android host has source-integrated OpenXR session/frame and stereo swapchain lifecycle work, but its own host documentation says the Android activity still presents a diagnostic TextView, submits zero projection layers, and has no visible Experience renderer; physical Quest 2 compatibility is also unverified. MyVR issue [#42](https://github.com/TrentBest/TheSingularityWorkshop.MyVR/issues/42) establishes the upstream owner gate: first render Experience 0 (the Workshop Moniker), then transition into the distinct Workshop Experience, with the Vulkan render path, stereo projection submission, CI/package checks, and desktop/headless proof completed before requesting headset time. The shop must enter through that canonical Workshop Experience route; it must not bypass or redefine the Moniker/Workshop transition. The shop-specific MyVR manifestation follows that prerequisite and is not claimed to be implemented. Its implementation handoff is tracked in [MyVR issue #48](https://github.com/TrentBest/TheSingularityWorkshop.MyVR/issues/48), which defines the canonical Workshop-to-shop route, identity dependencies, first spatial vertical slice, semantic interaction boundary, and acceptance evidence.

Input is semantic:
- mouse/keyboard, controller, gaze, and tracked-hand gestures are source modalities;
- host and FSM_UserIO adapters map those modalities to semantic intents such as focus, inspect, select, take, place, rotate, and open;
- SURPS/owning domain contracts validate meaning and state transitions;
- Renderer/Visualize present the resulting authoritative state;
- Physics owns collision and physical interaction outcomes.

A tracked-hand gesture is not a committed world action by itself. Reach, collision, grasp constraints, and placement outcomes must come from the actual host and owning physical domains. The same semantic action should remain available through accessible non-VR controls.

## Ownership boundaries

| Concern | Authority |
|---|---|
| Book identity, registered sourcebooks, campaign composition, rule activation | SURPS |
| Miniature and terrain identities, models, variants, rights, asset provenance | Contributing asset/domain repositories |
| Shop narrative, institution identity, scene/beat continuity, destination routing | StoryBuilder |
| Simulated currency, quotes, stock exchange, transaction, receipt, idempotency | Economy |
| Participant journey, host policy, basket/selection orchestration, trusted session | Experience / trusted host |
| Scene representation, geometry presentation, rendering | Renderer / Visualize / GUI |
| Semantic input mapping and modality adapters | FSM_UserIO / Gestures / host |
| Collision, contact, reach constraints, physical outcomes | Physics / authoritative host |
| Creator projects, authored revisions, asset intake, provenance, licensing, and publication | CreatorNetwork |
| Authored brush paths and editable creative history | Experiences |
| Brush/contact/material-transfer physics and evidence | Physics |
| Retained paint/surface payloads | Visualize |
| Optional print-export rights and deliverable asset | Owning asset domain |

## Delivery gates

1. **Current browser proof:** the Pages root enters through the full-viewport first-person WebGPU greybox; retain the illustrated catalogue, book inspection, local tabletop draft, generated scene artifact, and executable domain traces as supporting workspaces and evidence. Do not label the greybox as the authoritative Renderer/Visualize/SceneSession host.
2. **Walkable shop greybox:** a real first-person host presents the entrance, shelves, display cases, terrain wall, and central table. Prove movement, focus/inspect, open/read, carry, and place with stable identities. Checkout is not required for this gate.
3. **Canonical content-to-scene binding:** every visible book, miniature, and terrain component resolves to a canonical domain identity and an approved asset. Planned content is visibly distinguished from available content.
4. **Digital kit assembly:** validate terrain-kit manifests and demonstrate assembly/placement in a digital tabletop or game environment, with authoritative ownership and Physics boundaries.
5. **MyVR manifestation:** reuse the host-neutral scene/content and semantic-intent contracts through MyVR's verified supported APIs. Hardware and tracked-hand support must be tested before being claimed.
6. **Creator painting and publication:** reuse the existing Experiences → Physics → Visualize → Renderer path for authored strokes, supported material transfer, retained surfaces, and presentation; publish accepted covers/illustrations/finishes through CreatorNetwork with rights and provenance. SURPS only binds those assets to canonical content identities.
7. **Optional miniature/terrain manufacture:** where the owning domain supplies a rights-cleared, validated manufacturing representation, hand it to the Workshop's manufacturing/3D-printing capability with scale, units, material, orientation/support constraints, source revision, licence, and provenance intact. A digital preview is not a print-ready model, and SURPS does not implement a slicer or printer driver. This gate must not block digital play.
8. **Economy exchange:** add only through Economy's verified simulated purchase contract and a trusted host adapter. Keep purchase, entitlement, campaign selection, and rule activation distinct.

## Regression coverage

The SURPS shop regression suite now asserts that this MyVR handoff remains linked from the destination contract and cinematic brief, so the cross-repository implementation dependency cannot silently disappear during later documentation or Pages work.

## Current maturity and non-claims

The Pages root is now a full-viewport immersive entry shell around docs/game-store-fps.html. The underlying FPS scene is still a procedural WebGPU greybox with limited local book interaction, a tested but browser-local navigation state module, and a source-pinned, tab-local Creator Desk prototype; docs/game-store.html remains an illustrated 2D browser workspace with a generated canonical book catalogue, local tabletop draft, and explicit book-lifecycle proof. The Renderer → Visualize shop specimen is a CPU/SVG artifact with provenance. These are useful foundations, not a walkable 3D shop, production FPS host, GPU-rendered world, MyVR integration, miniature catalogue, terrain-kit assembler, tracked-hand experience, durable multiplayer session, or checkout implementation.

This document records the target and the gates. It does not change those maturity claims.

## Singularity City exterior — implemented first pass

The first-person WebGPU shop now continues beyond its entrance into a walkable city plaza. The SURPS Shop threshold now has a layered ceremonial canopy, fluted gold-accented supports, and a broad forecourt marker. The boulevard opens toward eight primary stepped towers with offset sky-lobbies, cantilevered terraces, open crown frames, and gold ribs; four elevated transit bridges cross the district, and six additional distant tower silhouettes extend the skyline beyond the immediate plaza. The player can walk out of the room and explore the plaza; authored tower footprints participate in the local collision checks.

This remains authored procedural environmental geometry using the existing custom WebGPU path; the new facade and skyline detail improve visual scale but do not add simulated city services or building interiors. It is not a simulated city, does not expose skyscraper interiors, and is not yet a Renderer/Visualize/Physics-backed host scene. SingularityBunnies now supplies the explicit external-destination consent dialog and confirmed same-tab handoff to this SURPS destination; its cancel path keeps the visitor in the habitat. Leaving this SURPS scene leads outward into Singularity City rather than back to Bunnies. These are separate browser Pages experiences, not a shared host session or StoryBuilder-authoritative runtime transition. The SURPS destination now makes the intended relationship more legible: a ceremonial shopfront at human scale, surrounded by a much larger skyline.
