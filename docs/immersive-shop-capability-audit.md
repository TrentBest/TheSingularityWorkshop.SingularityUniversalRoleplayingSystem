# Immersive SURPS shop — capability audit

**Audit date:** 2026-12-05  
**Scope:** SURPS, Economy, Experiences, and Renderer development branches  
**Purpose:** Complete the discovery gate for issue #18 before adding runtime or commerce primitives.

## Executive finding

The current SURPS shop is a useful catalogue and interaction prototype, but it is not yet a first-person spatial Experience. The repository already has a generated Economy-backed catalogue, illustrated shop interior, accessible destination links, browser-local basket/credit presentation, and a local tabletop draft. Those assets are reusable inputs, not proof of a spatial runtime, authoritative inventory, or completed transaction.

The adjacent repositories contain important foundations, but no inspected source establishes a complete first-person shop → inspect → select → tabletop → simulated checkout path. The vertical slice must therefore be assembled through the existing ownership boundaries, not simulated by adding a second shop engine inside SURPS.

## Findings by owner

### SURPS — rules, book identity, and campaign composition

**Present**
- The rulebook backlog is the source for SURPS book identities and publication metadata.
- The current Pages store projects the backlog into Economy's creator-shop catalogue and generates original covers and miniature/terrain artwork.
- The illustrated floor has accessible destinations for book shelves, miniature/terrain cases, and the adventure table.
- Browser basket/pretend-credit and tabletop state are explicitly local presentation drafts. The tabletop can be exported as JSON and reproduced physically.

**Not present**
- First-person navigation, spatial object interaction, or a runnable host scene.
- Authoritative shared basket, stock, ownership, entitlement, or checkout state.
- A trusted campaign host that activates selected books/rules for a session.

SURPS should continue to own canonical book identity, rule meaning, and the distinction between available, owned, selected, and active-in-session. It should not implement a parallel commerce ledger or claim the illustrated store is a walkable world.

### Economy — shared economic vocabulary and execution

**Present in the inspected development source**
- `Money`, `CommerceItem`, `EconomyShop`, `MarketplaceOffer`, `EconomyTransfer`, and `EconomicExecutionResult`.
- `CreatorShopCatalog` and its editor/serialization path for creator-defined catalogue composition.
- `SimulationLedger`: process-local fictional-currency issuance, account-to-account transfer, retirement, and balances derived from journal postings.
- `ProductionInventory`: process-local recipe/resource inventory execution with operation-ID replay protection. This is production-resource inventory, not a shop's SKU/stock reservation service.

**Explicit gaps**
- No shop cart or quantity-aware order lifecycle.
- No product stock/reservation or buyer-owned item inventory service.
- No purchase orchestration connecting eligibility, quoted price, stock, debit/credit, grant, receipt, and entitlement.
- No shop-level idempotency/replay contract or durable/distributed transaction boundary.
- `EconomicExecutionResult` records an observation/value; it does not itself execute an operation, enforce idempotency, verify an external message, or reconcile settlement.

The Economy guide `docs/GAME_STORE_PATTERNS.md` explicitly assigns inventory, purchase processing, pricing rules, and player balances to the Experience today. The broader Economy architecture documents a process-local simulated ledger, but also states that it is not checkout. Issue #18 deliberately assigns reusable simulated balances, inventory exchange, transactions, receipts, and idempotency semantics to Economy; that is a domain ownership decision to implement there before SURPS consumes it.

**Boundary:** no real payment provider, card credentials, banking, or redeemable value is part of this vertical slice. The fictional card is only an in-world interaction prop. Never collect real card data.

### Experiences — identity, composition, and semantic interaction

**Present**
- `TheSingularityWorkshop.Experiences.Contracts` implements pure requirement validation, deterministic capability/provider matching, immutable artifact identity checks, and dependency-closure validation.
- The semantic interaction contract distinguishes a semantic requirement from a host-selected provider, artifact identity, authorization, and composition.
- Castle Siege has a deterministic abstract rules core and immutable session-report snapshot with tests.

**Not established by the inspected sources**
- A completed host provider catalogue and negotiation/activation path for the shop.
- A runnable first-person scene host or a complete spatial input adapter.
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
2. **Spatial proof:** create one bounded shop scene with one shelf, one inspectable book, one selection affordance, and one tabletop destination. Label whether each stage is conceptual, generated, or connected to a runnable host.
3. **Semantic request:** express inspect/select/place actions as host-neutral semantic requests. Validate actor, target, phase, and preconditions in the owning Experience/domain; reject invalid requests without mutation.
4. **Economy transaction proof:** implement the smallest reusable Economy-owned simulation contracts for stock/availability, order lines, operation identity/idempotency, atomic value movement, item grant, and receipt. Keep persistence/distributed coordination explicitly out of scope unless separately implemented.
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
- SURPS: `docs/economy-store-integration.md`, `docs/living-experience-contract.md`, `docs/world-opportunities-and-economy.md`, and issue #18.
