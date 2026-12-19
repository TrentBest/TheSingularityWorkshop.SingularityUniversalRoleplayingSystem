# Immersive SURPS shop — capability audit

**Audit date:** 2026-12-18  
**Scope:** SURPS, Economy, Experiences, and Renderer development branches  
**Purpose:** Complete the discovery gate for issue #18 before adding runtime or commerce primitives.

## Executive finding

At the inspected `development` head, SURPS has canonical book identity/catalogue contracts, a minimal authoritative scene-session proof, and a newly integrated interactive shop-floor prototype. The active-branch prototype reads a generated projection of the canonical 103-book backlog, supports category filtering and sourcebook inspection, lets participants bring selected books to a central tabletop, and saves/restores/exports a versioned browser-local session draft. It deliberately has no prices, checkout, authoritative stock, ownership, or miniatures. The illustrated shop interior remains a secondary 2D workspace; the separate FPS blockout is walkable but not host-integrated. Draft PR #17 still contains a separate, broader illustrated storefront and Economy build-time catalogue composition; it remains divergent and is not merged. Treat its additional assets and Economy integration as reference material, not active-branch implementation.

The adjacent repositories contain important foundations. SURPS now has an exact-head validated catalogue-driven scene-generation sample connecting its participant-visible SceneSession projection to Renderer and Visualize. The Pages artifact and CiAi evidence runs passed at d8d4eef3; the scene emitted 103 ordered commands and a 104-entry resource catalogue, with exact source commits recorded in its manifest. This is a bounded CPU/SVG proof, not a complete first-person shop → inspect → select → tabletop → simulated checkout path. The vertical slice must continue through the existing ownership boundaries, not by adding a second shop engine inside SURPS.

## Development follow-up — first shop-floor slice

The first active-branch presentation slice is now committed on `development`: `docs/game-store.html`, `docs/assets/game-store-catalog.json`, `docs/assets/game-store-art/store-interior.svg`, `scripts/generate_surps_game_shop_catalog.py`, and `tests/python/test_game_shop.py`. The SURPS Pages landing page links to the shop. The Pages build checks the generated catalogue and the shop's local tabletop/payment boundary. The catalogue generator projects book identity/status/scope from `.surps/rulebook-backlog.json`; it does not create a second catalogue authority.

The table currently composes books only. Miniatures/terrain remain withheld until domain-owned identities/assets are ready. Selecting a book for a session is not purchase, entitlement, or rule activation. No checkout UI is exposed in this slice. A new sample at samples/SurpsCatalogueSceneProof projects the generated catalogue through SceneSession → RenderSceneSnapshot → RenderFrame → RendererFrameAdapter → Visualizer → SvgVisualizerBackend and emits an SVG plus an identity/resource manifest. Exact-head Pages run 47767268303 passed at d8d4eef3; the artifact contains 103 sourcebook entities, 104 typed resources, and 103 ordered commands. The manifest records exact SURPS, Renderer, Visualize, FSM_API, ProtocolAi, and MicroBundleDomain commits. CiAi evidence run 47767268065 also passed. This does not establish a production Experience-host integration or GPU presentation; the separate standalone FPS blockout is documented below, and the Pages deploy job was skipped. The next milestones remain a real spatial/host path and a verified Economy-backed purchase-to-entitlement adapter.

## Development follow-up — first-person spatial prototype (2026-12-18)

The first-person shop is no longer wholly future work. `docs/game-store-fps.html` now contains a bounded WebGPU room with first-person movement/look, shelf/book focus, a catalogue-backed take/open flow, a two-page CORE Spying reader, and a proximity-targeted Creator Desk. The desk pins the CORE Spying book identity, supports a separate local draft, saves only in tab-scoped session storage, and exports Markdown with a non-canonical/not-published notice. The page remains an experimental browser presentation. It is not yet a production Workshop Experience host, and its local interaction state is not authoritative SURPS state.

The existing generated Renderer/Visualize scene proof and the WebGPU blockout are separate artifacts:
- **Renderer/Visualize proof:** canonical catalogue and participant-visible SceneSession projection → Renderer frame → Visualize SVG, with source revision evidence. CPU/SVG artifact generation only.
- **WebGPU blockout:** locally rendered first-person spatial room, local book interaction, and source-pinned tab-local Creator Desk. No live SceneSession proposal/adjudication, Physics collision/contact, Renderer/Visualize frame consumption, StoryBuilder scene manifest, connected Hermit runtime, durable creator project, or trusted host integration yet.

The next integration milestone is to connect the tested browser navigation state model ([contract and tests](first-person-navigation-boundary.md)) to the host-owned FSM_UserIO semantic adapter. A separate compile/run consumer proof demonstrates the actual FSM_UserIO development envelope entering SURPS `SceneSession` through a host adapter; see [SurpsUserIoInteractionProof](../samples/SurpsUserIoInteractionProof/README.md). The browser page still does not use that adapter, and the navigation tests are not a browser/device smoke test. After the input boundary is connected, add the capability-scoped Hermit adapter through a trusted host and verify the full handoff with reproducible runtime evidence. Do not describe this as a completed playable Experience until the host can enter, inspect, take, open, stage/place, and adjudicate through the owning domains.

## Findings by owner

### SURPS — rules, book identity, and campaign composition

**Present on `development`**
- The rulebook backlog is the source for SURPS book identities and publication metadata.
- Canonical book descriptors and the experience book-selection schema distinguish book availability from explicit campaign selection.
- `SceneSession` is a minimal authoritative scene aggregate with revision-bound interaction proposals and adjudication. Construction now rejects cyclic parent graphs while allowing self-parented world roots; tests cover both cases. It remains process-local proof code, not a durable shop host.

**Present only on draft PR #17's feature branch**
- `docs/game-store.html`, the illustrated 2D hobby-store floor, destination markers, browser-local basket/pretend-credit, and browser-local tabletop draft.
- `samples/SurpsEconomyStore` checks out Economy `development`, builds against its source project, and composes the canonical book backlog into an Economy `CreatorShopCatalog`. The sample uses catalog identities/prices/media and export/import round-trip; it does **not** call `SimulationPurchaseBook` or execute a purchase.
- The PR branch is divergent from current `development` (68 ahead / 7 behind) and remains draft. Its work is not treated as active-branch implementation.

**Present on `development` as a bounded prototype**
- `docs/game-store-fps.html` is a first-person WebGPU blockout with bounded WASD/arrow movement, drag-look, catalogue-backed book focus/take/open, a two-page reader loaded from the authored CORE Spying source, and a proximity-targeted Creator Desk. Movement/look state now comes from the tested renderer-independent `docs/assets/shop-navigation.mjs` module. Node tests cover movement, collision sliding, look bounds, frame-delta caps, and input cleanup; they do not substitute for browser/WebGPU device smoke evidence or FSM_UserIO host integration. The desk saves only in the current browser tab and exports Markdown; it does not create a durable creator project or invoke Hermit.
- The blockout's camera, focus, take/open, and staging state are local presentation state. It does not submit authoritative `SceneSession` intents, use Physics collision/contact, consume a live Renderer-selected frame or Visualize scene, or run inside the production Workshop Experience/MyVR host.
- The catalogue → `SceneSession` → Renderer → Visualize sample remains a separate deterministic CPU/SVG artifact proof. It does not make the WebGPU blockout a Renderer/Visualize-backed runtime.

**Still not present on `development`**
- An integrated Economy purchase adapter, authoritative shared basket, stock, ownership, or entitlement state.
- A trusted campaign host that activates selected books/rules for a session.
- A production spatial input/Experience provider path, durable session persistence, multiplayer coordination, or authoritative shop runtime.

SURPS should continue to own canonical book identity, rule meaning, and the distinction between available, owned, selected, and active-in-session. It should not implement a parallel commerce ledger or claim the illustrated store is a walkable world.

### Economy — shared economic vocabulary and execution

**Present in the inspected development source**
- `Money`, `CommerceItem`, `EconomyShop`, `MarketplaceOffer`, `EconomyTransfer`, and `EconomicExecutionResult`.
- `CreatorShopCatalog` and its editor/serialization path for creator-defined catalogue composition.
- `SimulationLedger`: process-local fictional-currency issuance, account-to-account transfer, retirement, and balances derived from journal postings.
- `SimulationPurchaseBook` (Economy `development`, exact source commit [`3c6472c`](https://github.com/TrentBest/TheSingularityWorkshop.Economy/commit/3c6472c79efac9d003f74f375ec73fe0cc30b7bc)): a single-item purchase coordinator that validates the registered seller account against the canonical item's seller, checks buyer funds and stock, posts a typed fictional-currency debit/credit, decrements private process-local stock, and returns an idempotent receipt. Its exact-head [.NET Tests run 537](https://github.com/TrentBest/TheSingularityWorkshop.Economy/actions/runs/47477592638) passed; Economy Pages build run [439](https://github.com/TrentBest/TheSingularityWorkshop.Economy/actions/runs/47477592888) also passed.
- `ProductionInventory`: process-local recipe/resource inventory execution with operation-ID replay protection. This remains distinct from shop stock.
  
**Explicit gaps**
- No multi-line cart or order lifecycle; `SimulationPurchaseBook` accepts one listing per purchase operation.
- No stock reservation/hold lifecycle or buyer-owned item inventory/entitlement service. The purchase book decrements its private listing quantity but does not grant a SURPS book or asset.
- No SURPS-side adapter currently consumes `SimulationPurchaseBook`; the inspected SURPS solution has no Economy project/package reference. Do not copy the purchase logic into SURPS. Establish a reproducible development-branch dependency/build path before adding a concrete adapter.
- No durable persistence, restart recovery, or distributed transaction boundary; the purchase book and ledger are process-local.
- `EconomicExecutionResult` records an observation/value; it does not itself execute an operation, enforce idempotency, verify an external message, or reconcile settlement.

The earlier audit's statement that Economy lacked any coordinated purchase primitive is now stale: `SimulationPurchaseBook` supplies a bounded single-item simulated purchase with stock decrement and replay protection. It does not complete the whole SURPS journey: SURPS still owns the entitlement/grant, campaign selection, and rule activation, and the Experience owns the basket and participant flow. Economy's GitHub release list is empty; no package publication was established during this audit, so this documentation update does not imply that SURPS can consume a published package today.

**Boundary:** no real payment provider, card credentials, banking, or redeemable value is part of this vertical slice. The fictional card is only an in-world interaction prop. Never collect real card data.

### Experiences — identity, composition, and semantic interaction

**Present**
- `TheSingularityWorkshop.Experiences.Contracts` implements pure requirement validation, deterministic capability/provider matching, immutable artifact identity checks, and dependency-closure validation.
- The semantic interaction contract distinguishes a semantic requirement from a host-selected provider, artifact identity, authorization, and composition.
- Castle Siege has a deterministic abstract rules core and immutable session-report snapshot with tests.

**Not established by the inspected sources**
- A completed host provider catalogue and negotiation/activation path for the shop.
- A production runnable first-person Experience host or a complete spatial input adapter.
- A production persistence/session authority for this shop.
- A completed rendered Castle Siege or shop host Experience. Its tabletop vertical slice explicitly separates the implemented rules/report from future host presentation.

An Experience manifest should declare semantic capabilities, not browser key bindings or a concrete host implementation. The host resolves immutable providers and dependencies before activation. A capability match does not authorize a purchase or mutate domain state.

### Renderer — observer-relative representation and presentation handoff

**Present**
- Observer geometry and representation policy foundations, Event Horizon concepts/buckets, semantic anchors, visibility/observation contracts, and renderer-neutral `RenderView`, `RenderDrawCommand`, and `RenderFrame` models.
- Renderer documentation describes the intended split: Experience owns authoritative world state; Renderer selects observer-relevant representation; Visualize or another adapter presents it; GUI/host owns panel and destination layout.

**Not established by the inspected sources**
- One complete production observer → selection → frame assembly → presentation pipeline.
- A production spatial manipulation/interaction system for shop objects.
- A concrete GPU/backend execution proof for the full shop scene.

The spatial-affordance document is an architectural direction and implementation plan, not evidence that a shop-ready interaction provider already exists. Renderer must not own product semantics, checkout policy, stock, or purchase truth.

## Proposed vertical slice and dependency order

1. **Catalogue identity:** keep SURPS book IDs and Economy commerce IDs linked explicitly; never infer identity from display names or artwork.
2. **Spatial proof:** the first bounded generated scene is now authored: canonical book identities become participant-visible SceneSession entities and then Renderer/Visualize draw commands. Validate the exact-head Pages build and generated SVG/manifest first. The next increment is a real host scene with shelf navigation, inspect/select affordances, and a tabletop destination; keep generated, interactive, and host-connected stages explicitly distinguished.
3. **Semantic request:** SceneSession currently projects book visibility and an inspect affordance, and its existing tests cover revision-bound proposals/adjudication. The sample does not yet submit spatial inspect/select/place intents from a host. Add host-neutral semantic requests only when a host can supply actor, target, phase, and preconditions; reject invalid requests without mutation.
4. **Economy transaction proof:** use Economy's existing `SimulationPurchaseBook` for the bounded single-item debit/credit, private stock decrement, operation identity, and receipt. Port the direct-source checkout pattern already demonstrated by draft PR #17 (checkout Economy `development` to `dependencies/Economy`, reference its project, and record the exact checked-out SHA) onto `development`; then add the narrow purchase-to-entitlement adapter. Keep multi-line baskets, reservations, persistence, and distributed coordination explicitly out of scope until implemented. The successful purchase receipt is an input to SURPS-owned entitlement logic; it is not itself a grant.
5. **Host result:** only display a completed simulated purchase after an authoritative Economy outcome. Distinguish rejected, failed, duplicate/replayed, and committed outcomes.
6. **Campaign selection:** make owned/available books explicitly selectable for a session. Selection does not imply purchase; purchase does not activate rules. SURPS campaign composition owns activation.
7. **Reproducibility:** every digital state change must have a paper/tabletop procedure or an exportable deterministic record sufficient to reproduce the scene.

## Acceptance gates

- No duplicate catalogue, currency ledger, shop stock, or purchase authority in SURPS JavaScript.
- No real-money/payment-provider integration or real card data.
- No claim of multiplayer, durable persistence, or authoritative ownership until the host and storage paths prove it.
- No claim of a first-person playable Experience until a real host can enter, inspect, select, and place an item through semantic interactions.
- No claim of a production Renderer pipeline from SVG animation or a generated frame alone.
- Tests cover deterministic outcomes, duplicate operation replay, insufficient funds, unavailable stock, stale quote/selection, and failure before any authoritative mutation.
- Changes stay on `development`; preserve `master`. Do not create branches, merge, publish, release, deploy, or delete branches as part of this audit.

## Source references

- Economy: `docs/GAME_STORE_PATTERNS.md`, `docs/ARCHITECTURE.md`, `docs/SIMULATED_ECONOMIES_AND_CREATOR_COMMERCE.md`.
- Experiences: `docs/EXPERIENCE_COMPOSITION_MODEL.md`, `docs/contracts/SEMANTIC_INTERACTION_REQUIREMENTS.md`, `experiences/CastleSiege/design/TABLETOP_VERTICAL_SLICE.md`.
- Renderer: `docs/SPATIAL_SEMANTICS_AND_AFFORDANCES.md`, `docs/LIVING_RENDERER.md`, `docs/PRESENTATION_HANDOFF.md`.
- SURPS: `samples/SurpsCatalogueSceneProof/Program.cs`, `docs/catalogue-driven-shop-scene.md`, `docs/world-opportunities-and-economy.md`, `docs/immersive-scene-experiences.md`, `docs/experience-composition.md`, `docs/Theory/tabletop-campaign-composition.md`, and issue #18.
- Economy purchase primitive: [source](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/SimulationPurchaseBook.cs), [tests](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/tests/TheSingularityWorkshop.Economy.Tests/SimulationPurchaseBookTests.cs), and [API boundary](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/docs/API/SimulationPurchaseBook.md).
