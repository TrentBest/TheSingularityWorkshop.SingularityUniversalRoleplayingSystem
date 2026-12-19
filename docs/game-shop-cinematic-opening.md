# SURPS Game Shop — Cinematic Opening Brief

**Status:** first 2D browser cut implemented; first-person WebGPU blockout prototype implemented; full-viewport shop entry and bounded walk-through are the default on `development`; the silent 2D opening remains available as a secondary experience; Creator Desk prototype added; authoritative Renderer/Visualize/SceneSession integration remains future work  
**Owner:** SURPS Experience presentation  
**Narrative coordination:** StoryBuilder  
**Presentation targets:** Visualize for scene composition, Renderer for representation/execution, CreatorNetwork for rights-cleared music/SFX/voice assets  
**Implementation boundary:** the Pages root opens the first-person WebGPU shop. The illustrated `game-store.html` catalogue/tabletop workspace and silent 2D opening remain secondary workspaces; the FPS scene is not yet the authoritative production host.

## Creative intent

The shop is the visitor's first tangible invitation into tabletop roleplaying. Do not open on a catalogue, a logo animation, or a conventional website hero. Let the visitor arrive somewhere that feels inhabited and worth exploring.

**Working title:** *The Adventure Is Waiting*

**Promise:** worlds are made tangible here: ideas become books, books become campaigns, and a table becomes a place where people make a story together.

The opening is a short, skippable, diegetic arrival. It should explain the shop's purpose without taking control away from the visitor. The last frame must hand off cleanly into the existing shelf/table experience.

## Opening sequence — implemented 24-second 2D cut

| Time | Picture / camera | Sound / narration | Narrative purpose |
|---|---|---|---|
| 0–4s | Fade from near-black into the existing illustrated shop interior; establish the room and its warm lantern pools. | Silent; no automatic voice or music. | Establish place and mood using the asset that actually exists. |
| 4–8s | A restrained 2D pan/zoom begins across the sourcebook shelves. | Silent caption: “Every shelf holds another world to discover.” | Connect the room to SURPS sourcebook discovery. |
| 8–12s | The view sweeps across the illustrated display cases and shelves. | Silent caption: “Find the books that give an adventure its shape.” | Introduce the real catalogue interaction without implying selectable miniatures. |
| 12–16s | The composition travels toward the room's center. | Silent caption: “Bring your chosen worlds to the central table.” | Preview the implemented tabletop draft workflow. |
| 16–21s | The illustration settles into a wider view. | Silent caption: “Make a place for the story to begin.” | Shift from browsing to preparation. |
| 21–24s | “The Adventure Is Waiting” resolves with visible Enter the shop and Skip intro links. | Silent title card. | Hand control to the visitor. |

The first cut is a silent 2D browser composition using the existing `store-interior.svg`, with CSS camera-style pan/zoom, five timed caption beats, a visible shop handoff, and replay. Skip/Enter controls remain available throughout. Reduced-motion disables the camera and timed captions and presents the final title directly. There is no audio element, autoplay voice, 3D camera, or GPU rendering in this cut.

## MyVR implementation handoff

The MyVR counterpart is tracked in [MyVR issue #48](https://github.com/TrentBest/TheSingularityWorkshop.MyVR/issues/48), downstream of the canonical Moniker → Workshop Experience gate in MyVR #42. The route into this destination must use the published Experience identity and StoryBuilder-owned place/scene references; SURPS does not invent either.

The first MyVR proof is deliberately a bounded spatial room with an inspectable canonical book (only when its identity and approved asset are available) and a central tabletop staging point. Miniature displays and terrain-kit assembly remain future expansions gated by contributing domains' canonical content, rights, geometry, and assembly/placement contracts. This is a digital-play destination; optional rights-cleared print export is secondary.

The MyVR issue defines implementation ownership, semantic input boundaries, exact acceptance evidence, and the rule that no headset request should be made until avoidable software work is complete. The current 2D cinematic remains the only implemented opening; the MyVR manifestation is not yet implemented.

## Destination beyond the current 2D cut

The longer-form destination is the **Singularity Games Shop**: the participant arrives just inside the entrance in first person, with the book walls, miniature displays, terrain-kit collections, and central play table visible as a coherent place. The shop should make digital content feel tangible without suggesting physical fulfillment.

The future scene should reveal distinct content experiences:
- **Book shelves:** inspect an authored volume, open its reader, and stage it at the table.
- **Miniature displays:** inspect domain-owned digital figures and variants; collect them into bins or a tabletop composition only when their canonical identities and assets are available.
- **Terrain-kit walls:** browse compatible digital components and kits, then assemble them in the Workshop's digital tabletop/game environment.
- **Central table:** turn selected books, miniatures, terrain, and maps into an explicit session composition.

The participant's primary destination is digital play in the Workshop's technology, with MyVR as an intended host target when its actual contracts support the experience. Optional 3D-print export may be exposed for rights-cleared models, but it is secondary, never required, and never presented as manufacturing or fulfillment. See the [Singularity Games Shop experience contract](singularity-games-shop-experience.md) for identity, ownership, portability, and delivery gates.

This is a target design. The silent 24-second illustrated 2D cut remains available as a secondary opening. The Pages root now opens a first-person WebGPU blockout with bounded WASD/arrow movement, drag-look, catalogue-backed book focus/take/open, a two-page CORE Spying reader, and a source-pinned Creator Desk with tab-local draft save and Markdown export. The blockout is local browser presentation: it does not yet consume a live SURPS SceneSession snapshot, Renderer-selected frame, Physics collision/contact, StoryBuilder scene manifest, miniature inventory, terrain assembly, MyVR, or print export. The Creator Desk is not a connected Hermit or CreatorNetwork workspace.

## Current shop implementation

The [`game-store-fps.html`](game-store-fps.html) page is the first interactive spatial cut and is loaded by the full-viewport Pages root. It follows the custom WebGPU presentation pattern proven in Visualize's Starbase 01 WebGPU runner; it does not use Three.js or a third-party scene engine. The room, shelves, books, display cabinets, central table, and Creator Desk are a procedural blockout. Book entries are loaded from the generated canonical shop catalogue, and the CORE Spying reader fetches its authored Markdown source. The Creator Desk pins the CORE Spying book ID and provides browser-tab-local drafting/export; it is not a trusted creator project. Taking/staging remains local presentation state only. The next integration step is to replace the blockout's local observer and interaction state with the owning host/Renderer/Visualize/Physics and SURPS SceneSession contracts, without duplicating those authorities.

The main `game-store.html` page remains the catalogue and tabletop-draft workspace (with its illustrated presentation retained as a secondary view); the first-person shop is the default Pages destination while its host integration is proven.

## Catalogue and tabletop draft

The browser shop loads the generated docs/assets/game-store-catalog.json projection of .surps/rulebook-backlog.json. Its category controls are generated from the category values actually present in that catalogue; the page does not maintain a second, hard-coded category list. The shelf count and category results therefore follow the canonical projection as it evolves.

JSON export creates a browser download from the current draft, removes its temporary link after activation, and defers object-URL revocation so the browser has time to consume the download. Export setup failures are surfaced in the shop status area; the page does not claim that a download completed when the browser only accepted the request.

Bringing a book to the table records its catalogue identity and descriptive fields in a local tabletop draft. The visitor can name a campaign/session, describe an opening scene, add notes, save and restore the draft in the current browser, or export it as JSON. This is local browser persistence, not a shared campaign service or authoritative book ownership.

Draft persistence is defensive: storage quota/security failures are reported in the page instead of escaping as unhandled errors. Restore resolves saved book IDs against the currently loaded canonical catalogue and rebuilds the selected entries from current catalogue data; stale or unknown IDs are rejected rather than trusted as presentation data.

## Handoff into play

The final illustrated composition hands off to the existing shop page. The visitor can then:
- browse the canonical SURPS sourcebook projection;
- inspect a sourcebook and follow its source link;
- bring a selected book to the central tabletop;
- prepare and export a tabletop draft.

The first-person WebGPU preview supports bounded camera walkabout, local book take/open, and the tab-local Creator Desk prototype. It does **not** yet provide Physics-backed collision/contact, authoritative inventory, actual tabletop placement, checkout, purchase, ownership, multiplayer, or persistent shared campaigns. The main catalogue page remains a 2D browser workspace. The cinematic must not imply those capabilities are live.

## StoryBuilder contract checkpoint

StoryBuilder has moved beyond the earlier proposed-only state: its [Authored Scene/Beat contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/AUTHORED_SCENE_BEAT_CONTRACT.md) now defines the read-only `storybuilder.authored-scene-beat.v1` manifest, normative JSON schema, deterministic exporter, logical scene identity, revision/supersession semantics, authored beat order and intent, text/accessibility alternatives, and exact media-asset revision/rights provenance. This is the correct narrative handoff surface for a host-neutral shop arrival.

The shop-specific assignment is still outstanding. StoryBuilder has not yet returned the canonical shop destination/place/scene/revision IDs, the authored arrival/browse/tabletop/play beat roster, or an exact exported shop manifest snapshot/digest in the SURPS handoff. SURPS must not manufacture those IDs or substitute local HTML element IDs. Once assigned, SURPS will map the authored beats to its own catalogue/tabletop semantics while retaining the StoryBuilder snapshot provenance. The manifest is not a renderer scene graph, a runtime scene, or evidence that any host has played the sequence.

## Workshop technology handoff — evidence-backed integration path

The shop should become a domain-owned scene that composes Workshop capabilities, not a second renderer or media platform. The following is the verified boundary from the current development sources inspected for this handoff:

| Capability | What exists in its owner repository | How SURPS can use it | What must not be claimed |
|---|---|---|---|
| StoryBuilder | The published read-only `storybuilder.authored-scene-beat.v1` manifest, schema, exporter, canonical scene/revision identity, authored beat order, provenance, accessibility text, and media-rights references | Consume an explicitly assigned shop scene/revision and retain the exact exported manifest bytes/digest; map its authored beats to SURPS-owned shop presentation | The manifest is authored narrative data, not a renderer scene graph or runtime; the SURPS shop-specific place/scene/beat assignment and exported snapshot are still pending |
| Renderer | Immutable, source-revisioned `RenderSceneSnapshot`, stable subject identity, semantic roles, typed resource catalog, and conversion to an ordered CPU-side `RenderFrame` | Represent shop-owned scene subjects and sourcebook identities with stable IDs; let observer context choose representation/detail | A frame is not GPU submission, resource lifetime management, or presented pixels |
| Visualize | `SvgVisualizerBackend` turns a `VisualizerFrame` plus geometry/material resources into deterministic CPU SVG; separate native Vulkan and browser WebGPU work has its own proof path | Generate inspectable scene artifacts from structured scene/frame data; later evaluate a real GPU path independently | Static SVG is not GPU rendering; software-Vulkan correctness is not physical-GPU performance or a SURPS end-to-end integration |
| CreatorNetwork | Existing `creator-network.channel/1`, provenance/rights declarations, `MediaAssetDescriptor`, `ContentReference`, and a loopback-only media Node/client | Carry finalized, versioned, rights-described original music, ambience, transition cues, voice, and attribution; Pages should consume approved immutable static media references directly | CreatorNetwork is not an audio authoring/playback engine; its current local Node is not a public media host and must remain loopback-only |

### Proposed SURPS scene proof

The next meaningful visual proof should be built from SURPS-owned data, not a hand-authored decorative scene that merely resembles the shop:

1. Project the canonical sourcebook catalogue into a small scene specimen: shelves, book volumes, the central table, and a visitor/observer viewpoint. Each volume keeps its canonical catalogue ID and status; no fabricated inventory or purchase state.
2. Give the scene a source identity and revision. Preserve book/subject identity independently from geometry and material resource IDs.
3. Produce a Renderer snapshot and frame using the actual supported source contracts. Record the selected representations and work counts so the visitor can inspect why the scene changed.
4. Feed the proven frame/resource shape into Visualize. Start with its deterministic CPU/SVG artifact path; treat browser WebGPU or native Vulkan as separate device-backed proofs with their own capability checks and output evidence.
5. Attach exact source SHA, workflow run, artifact link, and evidence classification to the Pages exhibit. The artifact should be a generated view of the SURPS specimen, not a substitute for SURPS authority.

The concrete Renderer-to-Visualize handoff pattern is already demonstrated in Visualize's `integrations/RendererAdapter/Proof/Program.cs`: a platform-neutral Renderer `RenderFrame` is adapted by `RendererFrameAdapter.Adapt` into a `VisualizerFrame`; the proof checks command count, entity identity, geometry/material resource IDs, representation, and order before submitting the same frame to `Visualizer` with `SvgVisualizerBackend` and a `VisualizerResourceCatalog`. The generated Renderer JSON and SVG are inspectable artifacts. This is a proven cross-repository adapter pattern, not yet a SURPS-owned scene or a GPU presentation path. The SURPS scene should adopt this pattern only after its own stable sourcebook identities and resources are defined.

This is a proposed integration sequence, not a claim that SURPS currently references Renderer/Visualize or that the FPS shop has been rendered by them. The generated CPU/SVG specimen remains a separate cross-repository proof; the Pages root remains the local first-person blockout until the production host integration exists.

### CreatorNetwork media path

The opening remains silent until a real creator-produced cue set is available and rights are declared. The intended first set is an identity motif, ambient bed, and transition cue. CreatorNetwork's current media boundary can describe and transport finalized bytes; it does not create the music or play it in the browser. Keep the final Pages media files immutable and versioned, require explicit attribution and rights scope, start playback only after visitor action, expose mute/volume/replay, and preserve a complete silent experience. Do not call the loopback Node from a public Pages visitor's browser.

## Authorship and authority

- **StoryBuilder:** owns the authored narrative spine, beat order, copy/voice script, continuity, provenance, and proposal-versus-canon status. This shop introduction is an Experience introduction, not an assertion that the fictional shop has a canonical history.
- **SURPS:** owns roleplaying meaning, book identities/catalogue projection, campaign composition, and the shop's domain-specific semantic interactions.
- **Experience host:** owns camera/input lifecycle, skip/continue behavior, focus, and transition into the running scene.
- **Visualize:** composes the scene/camera journey from structured scene data; it must not invent authoritative stock or world facts.
- **Renderer:** chooses and executes supported representations; the current SVG illustration is not evidence of a GPU/3D cinematic pipeline.
- **CreatorNetwork:** supplies optional music, sound effects, voice, and other creator assets with explicit rights/provenance. No external or generated asset is treated as cleared merely because it is available.

Keep the engineering build record separate from fictional canon. Label every shot as implemented, generated, conceptual, or awaiting a host capability.

## Production stages

1. **2D browser cut — implemented:** deterministic CSS timeline over the existing shop illustration, five timed caption beats, visible skip/enter links, replay, reduced-motion fallback, and silent operation.
2. **StoryBuilder narrative package — contract available, shop assignment pending:** StoryBuilder has now published the read-only `storybuilder.authored-scene-beat.v1` consumer contract, JSON schema, and deterministic exporter. SURPS still needs StoryBuilder to assign the shop's canonical destination/place/scene/revision and authored beat roster, then provide the exact exported manifest snapshot and digest. The manifest supplies narrative identity and authored intent; it does not supply a renderer scene graph. The current HTML is not yet a StoryBuilder-importable composition package.
3. **Visualize scene proof:** replace or augment the 2D pan with a deterministic structured scene/camera timeline when the supported scene contract is proven. Do not call the current HTML cut GPU or 3D.
4. **Renderer handoff:** select a supported output representation and document exactly which renderer path is exercised.
5. **CreatorNetwork media:** acquire rights-cleared original music/SFX/voice only after rights and attribution are recorded.
6. **Evidence:** automated tests and a reproducible Pages build; public deployment remains a separate human-authorized step.

## Acceptance criteria

- A first-time visitor understands that this is a place to discover SURPS books and prepare tabletop adventures.
- The sequence ends at the actual shop experience, not a disconnected landing page.
- All beats and assets have stable identities and provenance.
- The same authored sequence can be represented by more than one host/renderer.
- Missing audio or visual assets degrade gracefully.
- Skip and accessibility paths are first-class.
- No claim of walkable 3D, GPU-rendered cinematic, selectable miniatures, commerce, or shared persistence until those capabilities are independently verified.

## Current answer to “do we have an opening cinematic?”

**Yes — the first cut now exists on `development` as a silent, illustrated 2D browser sequence.** It is not a walkable 3D scene, a Visualize/Renderer-backed cinematic, or a deployed public route. The Site K-17 cinematic remains a separate SURPS experience.

## Singularity City exterior — implemented first pass

The first-person WebGPU shop now continues beyond its entrance into a walkable city plaza. The SURPS Shop threshold is marked, and the boulevard opens toward eight stepped low-poly towers with architectural ribs, gold accents, and elevated bridges. The player can walk out of the room and explore the plaza; authored tower footprints participate in the local collision checks.

This is a procedural visual blockout using the existing custom WebGPU path. It is not a simulated city, does not expose skyscraper interiors, and is not yet a Renderer/Visualize/Physics-backed host scene. The separate SingularityBunnies confirmation dialog and cross-site navigation/return adapter remain unimplemented. The SURPS destination itself is now large enough to see the intended relationship: a recognizable shop at human scale, surrounded by a much larger future city.
