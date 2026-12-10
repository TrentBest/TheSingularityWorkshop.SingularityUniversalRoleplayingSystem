# SURPS Immersive Book and Reading Contract

**Status:** Target contract with a first browser reading prototype  
**Owner:** SURPS for book identity/content and reading semantics; host/input/renderer owners for embodiment and presentation  
**Branch:** `development`

## Intent

The SURPS shop is intended to be an explorable place in which sourcebooks are physical, inspectable objects. A visitor should be able to approach a shelf, take a volume, examine its cover, open it, and read it as a book—not merely click a catalogue link.

The long-term Pages experience is an FPS shop floor. The first reading prototype is deliberately narrower: it presents a real sourcebook in a two-page spread and supports pointer/touch drag, keyboard, and explicit controls. Pointer drag is a gesture-shaped input proxy; it is **not** hand tracking or a 3D FPS implementation.

## Ownership boundaries

| Concern | Owner |
|---|---|
| Stable book identity, edition/version, title, authored content, ordered reading structure, content provenance, and reading semantics | SURPS |
| Canonical book descriptor, curated view, and domain MicroBundle references | SURPS |
| Shelf placement, book mesh, cover material, hand pose, grip, page geometry, lighting, camera, and page-turn animation | Renderer / Visualize / selected host |
| Physical hand/controller/gaze tracking and low-level gesture recognition | Gestures / input provider |
| Mapping a recognized gesture to a semantic interaction envelope | FSM_UserIO adapter |
| Authorization, current session revision, persistence, and consequential commit | Trusted host |
| Narrative framing, shop-floor encounters, cinematic beats, signage, and visitor journey | StoryBuilder coordinates; SURPS owns its implementation |
| Prices, inventory, checkout, ownership transfer, receipts, and fulfillment | Economy |

A renderer may animate a page turning, but the animation is not the authoritative reading-state change. An input provider may recognize a pinch-and-pull, but it does not decide whether the book can turn. The host submits a semantic proposal to SURPS and presents the accepted result.

## Book content model

A registered book descriptor remains the stable publication identity. It is not the content database and must not become a second ontology store.

A readable edition needs:

- stable book ID and immutable edition/version identity;
- title, publisher, cover/artwork references, and publication provenance;
- a canonical authored source reference;
- an ordered reading structure (chapters/sections and, when authored, page or spread boundaries);
- stable section/page IDs where deep links, annotations, or progress require them;
- content format and accessibility alternatives;
- references to the domain-owned rules, ontology records, MicroBundles, and providers discussed by the text.

The authored source remains authoritative. A generated reader projection may paginate content for a display size, but generated page boundaries are presentation layout, not new semantic content identities. A future print/digital fixed-layout edition may provide explicit page IDs and page boundaries.

The first browser reader now loads `docs/books/core-spying.reader.json`, a versioned projection manifest that identifies the CORE Spying book ID and edition, links to the canonical `core-spying.book.json` descriptor, records the authored Markdown source path and blob SHA, and declares the two-page presentation policy. The reader loads the descriptor and checks that its ID, title, edition, and declared source path agree with the projection manifest before loading the authored Markdown. The manifest records descriptor/source blob SHAs as provenance pins, but this browser prototype does not cryptographically verify those SHAs. Its current pagination is deliberately simple: it groups two Markdown blocks per page and two pages per spread. It does not yet preserve semantic section anchors as navigable page identities, discover arbitrary book descriptors from a registry, or provide bookmarks, annotations, or durable reading progress. Generated page boundaries are not canonical book content.

## Semantic interaction contract

The current scene proof already models an openable book with a paired-page index and supports open, close, and adjacent two-page turns through revision-checked intents. The initial semantic actions are:

- `book.inspect` — request the participant-authorized cover/metadata projection;
- `book.take` — propose moving the same book entity into the actor's inventory/held relationship;
- `book.open` — propose opening a closed book;
- `book.turn-page` — propose moving exactly one adjacent two-page spread forward or backward;
- `book.close` — propose closing an open book;
- `book.return` — propose placing the same book back onto a valid shelf/surface.

The scene aggregate now resolves consequences from explicit SURPS-owned `SceneActionEffect` declarations rather than comparing action IDs. `book.take`, `book.return`, `book.open`, `book.close`, and `book.turn-page` are example semantic IDs; each action's declared effect governs its precondition checks and committed mutation. An application can choose a different action ID without changing the domain consequence. Effects are included in `SceneSessionSnapshot`; snapshots that predate the field default to `None`, so restoring an older snapshot cannot silently introduce a state-changing effect. The [executable book lifecycle proof](book-lifecycle-proof.md) now runs the canonical CORE Spying descriptor through inspect, take, open, adjacent spread turns, close, and return using the actual C# aggregate, and the Pages build emits its deterministic trace.

A semantic page-turn intent must identify the book entity, actor, expected scene revision, and direction/delta. It must not contain renderer transforms, pixel positions, controller coordinates, or a claim that a gesture itself authorizes the change. A valid proposal is adjudicated under the session's current authority and then changes the reading spread. Rejected or stale proposals leave the book unchanged.

## Gesture mapping

A hand-tracking provider may recognize a deliberate page-turn gesture such as:

1. the hand is near the visible page and the book is open;
2. the participant pinches or otherwise selects the page edge;
3. the hand moves laterally across a configured threshold;
4. the participant releases to complete the gesture.

The adapter maps the recognized direction to a semantic `book.turn-page` proposal. It should use hysteresis/debouncing, reject accidental micro-movements, expose a non-gesture fallback, and respect handedness/accessibility preferences. The provider reports recognition confidence and source provenance where available; SURPS does not own gesture recognition or infer intent from raw hand coordinates.

For the first desktop prototype, a horizontal pointer/touch drag over the open spread is the proxy. Keyboard arrows and Previous/Next controls remain available. Reduced-motion preferences suppress the page-turn animation without changing the semantic result.

## FPS shop journey

The intended in-world flow is:

1. Enter the shop through the repository's cinematic threshold.
2. Move through a readable, navigable shop floor with clear orientation and an immediate return path.
3. Approach a shelf; the selected book is highlighted in-world and its cover/title/edition are inspectable.
4. Take the book; the same stable entity becomes held, with the hand/pose owned by the presentation/input stack.
5. Open the book; the camera/presentation frames a legible two-page spread.
6. Turn pages with the supported hand gesture; each accepted turn updates the semantic spread and the renderer animates the physical page.
7. Close and return the book; the shelf/book state is restored.
8. Offer an explicit transition from reading to the central adventure table, where selected books can be composed into a campaign/session.

The shop should feel like a real place: shelves with authored cover art, warm pools of light, readable signage, a central table, distinct book categories, and contextual explanations that appear when the visitor examines a volume. Avoid a generic catalogue grid as the primary interaction.

## StoryBuilder coordination

StoryBuilder owns the narrative and visitor journey, not SURPS book semantics or runtime adjudication. The SURPS destination brief is:

- **Place:** The Reading Room / Sourcebook Emporium.
- **Visitor promise:** physically browse the SURPS library, inspect a volume, open it, and explore its actual content.
- **Signature interaction:** take a book and turn a page through a deliberate gesture.
- **Teaching outcome:** understand that a book is a curated view over shared ontology and rules—not a separate competing rules database.
- **Honest current state:** catalogue and illustrated 2D shop exist; a browser-based CORE Spying reader supports pointer/touch swipe and keyboard; the authoritative scene proof supports revision-checked book open/close/paired-page-turn; a full walkable FPS host and tracked-hand gesture provider remain unverified/not implemented.
- **Handoff:** StoryBuilder composes the arrival/cinematic and diegetic journey; SURPS validates all content and implementation claims; Renderer/Visualize and FSM_UserIO/Gestures implement their respective presentation and input adapters.

This aligns with StoryBuilder's [Ecosystem Narrative Charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md) and [Repository Cinematic and Navigation Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_CINEMATIC_AND_NAVIGATION_CONTRACT.md). A link or narrative brief is coordination, not proof of a cross-repository runtime integration.

## Acceptance gates

- [x] Stable book descriptor and sourcebook Markdown already exist for CORE Spying.
- [x] Scene proof can open/close a page-bearing book and turn an adjacent two-page spread under revision control.
- [x] Browser reader can load CORE Spying and swipe/drag through generated two-page spreads.
- [x] Replace action-ID string dispatch with domain-owned `SceneActionEffect` declarations; validate effect-specific preconditions before adjudication and apply the declared consequence only on an accepted current-revision intent. Snapshot capture/restore preserves the declared effect.
- [x] Execute the canonical book lifecycle through `SceneSession` in a deterministic C# proof and publish the trace as a Pages build artifact.
- [x] Add the first versioned, book-identity-linked CORE Spying reader projection manifest; expand registry-driven discovery and validation across all readable books.
- [ ] Preserve authored section identities as navigable reader anchors and verify source provenance during build/CI.
- [ ] Validate all book descriptors and reader projections in CI, including missing source, invalid section identity, and provenance mismatch.
- [ ] Add durable reading progress/bookmarks only through a trusted host and explicit persistence contract.
- [ ] Connect the FPS shop to the authoritative scene session, with stable shelf/book identities and a real held-object relationship.
- [ ] Connect tracked-hand gestures through FSM_UserIO and a verified Gestures provider.
- [ ] Verify Renderer/Visualize page geometry, animation, and accessibility behavior in the actual host.
- [ ] Run the end-to-end Pages/host acceptance journey without claiming a static page is a trusted multiplayer runtime.

A successful static Pages build proves only that the browser artifact builds. It does not prove FPS navigation, hand tracking, trusted persistence, commerce, or a runtime connection to the scene aggregate.
