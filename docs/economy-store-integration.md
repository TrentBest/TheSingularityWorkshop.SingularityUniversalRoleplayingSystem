# SURPS Game Store and Economy integration

**Status:** The SURPS Pages build now composes its shop catalog through Economy's current `development` source. The browser storefront remains a static presentation prototype; it is not an authoritative checkout or campaign host.

## Ownership

- **SURPS** owns the rulebook backlog, sourcebook meaning and publication status, roleplaying content, and the store's miniature/terrain selection as SURPS experience content. It also owns the tabletop adventure draft and its paper-reproducible play path.
- **Economy** owns the shared commerce vocabulary and shop catalog contract: `CommerceItem`, `Money`, `EconomyShop`, `CommerceMediaReference`, `CreatorShopCatalog`, and immutable catalog editing through `CreatorShopCatalogEditor`. Shared cart, purchase, inventory, and checkout domain behaviors belong in Economy as those capabilities are introduced—not as a SURPS-specific commerce model.
- **The Pages experience** owns the shop's visual arrangement, browse interactions, local demonstration basket, pretend-credit presentation, and tabletop editor. It does not redefine Economy product, shop, or future transaction serialization.
- **A trusted host/runtime**, when introduced, supplies authorization, persistence, execution adapters, and verified outcomes around Economy's commerce and simulation contracts. Stock fulfillment may be an Economy capability with host-owned persistence/operations. StoryBuilder remains the authority for campaign narrative continuity.

The Economy `CommerceCatalogEntryState` is the creator's catalog-presentation state. It is not a SURPS manuscript publication status. SURPS publication status and LOD remain explicit SURPS metadata tags, so a draft book can be listed without being represented as a published book.

## Build-time composition

The Pages workflow:

1. Checks out `TrentBest/TheSingularityWorkshop.Economy` from `development`.
2. Records the exact checked-out commit in `assets/economy-source-provenance.json`.
3. Builds `samples/SurpsEconomyStore` against that source project—no copied Economy classes and no NuGet release is assumed.
4. Converts every record in `.surps/rulebook-backlog.json` into an Economy `CommerceItem`, with a stable product identity, `Money` price in the fictional `SCR` unit, source reference, category, tags, and generated cover media.
5. Uses `EconomyShop` and `CreatorShopCatalogEditor.AddProduct` to compose the shop and its eight miniature/terrain products.
6. Serializes with `CreatorShopCatalog.Export`, then imports the result with `CreatorShopCatalog.Import` against the existing snapshot to verify canonical round-trip compatibility.
7. Generates original SVG covers for all book records and original miniature/terrain artwork for the stock items.

The browser loads `assets/economy-shop-catalog.json`, which is Economy's versioned creator-shop document. The SURPS backlog remains the single authority for book identities and publication status; Economy owns the commerce projection. Product and shop identities are deterministic across builds.

## Checkout and simulation boundary

The virtual prices use `SCR` (SURPS Store Credit) and are play-money values. The browser basket, 1,000-credit demonstration balance, and owned-item list are local presentation state. They do **not** call Economy's `SimulationLedger`, create an authoritative account, or execute a transfer. The static Pages site has no trusted host process to run those operations.

Economy's process-local `SimulationLedger` is the correct shared foundation for fictional-currency issuance and transfers. It is not itself a cart, stock reservation, purchase coordinator, or durable account service. Those missing shared commerce behaviors should be designed in Economy rather than recreated in SURPS. Do not implement a second authoritative ledger or purchase model in JavaScript. When the SURPS store gains a trusted runtime host, that host should compose Economy's commerce and ledger contracts with authorization and persistence, then display verified outcomes.

Likewise, miniature placement and the adventure notebook currently serialize to versioned browser-local storage and downloadable JSON. They are a portable player draft, not shared campaign persistence, StoryBuilder continuity, or an authoritative SURPS rules runtime.

## Evidence and source links

- [Economy repository — development](https://github.com/TrentBest/TheSingularityWorkshop.Economy/tree/development)
- [Economy commerce contracts](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/Commerce.cs)
- [Economy shop contract](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/EconomyShop.cs)
- [Economy creator shop catalog serialization](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/CreatorShopCatalog.cs)
- [Economy immutable catalog editor](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/CreatorShopCatalogEditor.cs)
- [Economy simulated currency ledger](https://github.com/TrentBest/TheSingularityWorkshop.Economy/blob/development/src/TheSingularityWorkshop.Economy/SimulationLedger.cs)
- [SURPS store projection sample](../samples/SurpsEconomyStore/Program.cs)
- [Exact Economy source revision used by this Pages build](assets/economy-source-provenance.json)

No merge, package publication, Pages deployment, real payment, or branch deletion is authorized by this integration.
