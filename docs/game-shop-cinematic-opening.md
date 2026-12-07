# SURPS Game Shop — Cinematic Opening Brief

**Status:** first 2D browser cut implemented on `development`; Visualize/Renderer-backed 3D production remains future work  
**Owner:** SURPS Experience presentation  
**Narrative coordination:** StoryBuilder  
**Presentation targets:** Visualize for scene composition, Renderer for representation/execution, CreatorNetwork for rights-cleared music/SFX/voice assets  
**Implementation boundary:** the current shop is an illustrated browser prototype, not a walkable 3D/FPS host.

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

## Current shop implementation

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

The current implementation does **not** support walkable 3D navigation, authoritative inventory, checkout, purchase, ownership, multiplayer, or persistent shared campaigns. The cinematic must not imply those capabilities are live.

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
2. **StoryBuilder narrative package:** stable Experience/scene identity and a shared destination/beat declaration once the cross-repository schema is settled. The current HTML is not yet a StoryBuilder-importable composition package.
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
