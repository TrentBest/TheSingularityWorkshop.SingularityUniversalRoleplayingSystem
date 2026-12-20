# SURPS Game Store and Economy integration

**Status:** First build-time Economy catalog projection implemented on `development`; the shop reads the generated catalog as display metadata. This is not a live commerce or transaction integration.

## Ownership

- **SURPS** owns the rulebook backlog, sourcebook identity, publication status, LOD, roleplaying content, and the meaning of each book. It owns the player-facing tabletop draft and paper-reproducible play path.
- **Economy** owns shared commerce vocabulary and catalog serialization: `CommerceItem`, `Money`, `EconomyShop`, `CommerceMediaReference`, `CreatorShopCatalog`, and immutable catalog editing through `CreatorShopCatalogEditor`. Shared cart, purchase, inventory, and checkout behavior belongs in Economy as those capabilities are designed.
- **The Pages experience** owns visual arrangement, browse interactions, and local demonstration state. It does not redefine Economy product or transaction contracts.
- **A trusted host/runtime** must supply authorization, persistence, execution adapters, and verified outcomes. A static Pages site cannot provide those guarantees.
- **StoryBuilder** remains authoritative for campaign canon and continuity; a local tabletop draft is not a campaign record.

Economy's `CommerceCatalogEntryState` describes creator catalog presentation. It is not SURPS manuscript publication status. Keep SURPS status and LOD as explicit SURPS metadata.

## Implemented build-time composition

The tracked work is [SURPS issue #23](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/23), coordinated with [Economy issue #36](https://github.com/TrentBest/TheSingularityWorkshop.Economy/issues/36). The Pages workflow now checks out Economy `development`, records its exact SHA, builds `samples/SurpsEconomyStore` against the current root-level project, and emits `docs/assets/economy-shop-catalog.json` plus `docs/assets/economy-source-provenance.json`. The first-person WebGPU shop validates the Economy schema and joins products to SURPS books by stable `surps:book-id` tags. It also projects eight explicitly experience-owned miniature/terrain display kits through `surps:stock-id` and `surps:stock-kind` tags. Their generated SVG art and first-person geometry are illustrative blockouts, not domain-owned miniature identities, physical stock, measured inventory, or fulfillment claims. All products carry fictional SCR display prices; the page does not perform checkout.

1. The Pages workflow checks out `TrentBest/TheSingularityWorkshop.Economy` from `development` and records the exact commit SHA used by the build.
2. `samples/SurpsEconomyStore` builds against Economy's current root-level `TheSingularityWorkshop.Economy.csproj` (not the stale nested path in the original PR donor).
3. The sample converts every record in `.surps/rulebook-backlog.json` into an Economy `CommerceItem` with deterministic product identity, source reference, category, and SURPS status/LOD tags. It then adds eight separate, deterministic, digital experience-stock products (four miniature sets and four terrain/table kits), each with original generated SVG artwork and explicit illustrative-fidelity tags.
4. The sample composes the shop with `EconomyShop`; it serializes and imports with `CreatorShopCatalog` to prove canonical round-trip compatibility.
5. The resulting Economy catalog, generated book covers, stock artwork, and source provenance are generated Pages assets. The first-person shop displays books and the eight illustrative stock sets; the selected book or set can be staged as a local visual blockout on the central table. SURPS remains the authority for book identity and tabletop experience meaning, while Economy owns the serialized commerce projection.

This is a build-time projection, not a live federated catalog or runtime dependency. Do not copy Economy classes into SURPS or assume a NuGet release.

## Checkout and simulation boundary

Any fictional `SCR` (SURPS Store Credit) amount is illustrative play currency. A browser basket, pretend balance, or owned-item list is local presentation state; it does not create an authoritative account, reserve stock, execute a transfer, or fulfill an order. The eight miniature/terrain entries are virtual digital display kits with illustrative art and blockout geometry; they do not establish a domain-owned miniature catalogue, physical product inventory, or a claim that models are ready for print or fulfillment. Do not add real payment credentials or payment-provider integration to this prototype.

Economy's process-local simulation ledger is a shared foundation for simulated issuance and transfers, not by itself a cart, purchase coordinator, durable account service, or stock-fulfillment system. Design missing shared commerce behavior in Economy rather than recreating a SURPS-specific ledger. A future trusted host can compose Economy contracts with authorization and persistence, then present verified outcomes.

Likewise, browser-local miniature placement and adventure notes are portable drafts, not shared campaign persistence or authoritative SURPS rules execution.

## Source contracts

- [Economy development](https://github.com/TrentBest/TheSingularityWorkshop.Economy/tree/development)
- [Commerce vocabulary](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/Commerce.cs)
- [Economy shop](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/EconomyShop.cs)
- [Creator shop catalog](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/CreatorShopCatalog.cs)
- [Immutable catalog editor](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/CreatorShopCatalogEditor.cs)
- [SURPS integration work item](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/23)

No merge, NuGet publication, real payment, or branch deletion is authorized by this integration note.
