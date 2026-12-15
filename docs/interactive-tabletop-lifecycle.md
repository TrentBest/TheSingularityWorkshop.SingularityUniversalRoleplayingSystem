# Interactive tabletop object lifecycle

## Domain contract

A tabletop book, miniature, token, prop, or other scene object is an identified scene entity. A renderer may animate a hand reaching for it, but only the SURPS scene authority can commit a state change.

The current `SceneSession` supports a deliberately small authoritative lifecycle:

- **Take** moves an available entity into the acting participant's inventory container.
- **Place** moves an entity from that participant's inventory to a visible destination surface.
- **Open / close** changes the open state of a page-bearing book.
- **Turn page** advances or reverses exactly one paired spread (two pages) while the book is open.
- Every accepted action is adjudicated against the proposal's expected scene revision. A committed action advances the revision; stale proposals and invalid transitions do not mutate the scene.
- Observer projections include object placement and book spread state while continuing to omit hidden entities and hidden container links.

A book declares an even `PageCount` of at least two. `CurrentPage` is a zero-based, even index identifying the first page in the displayed pair. For a ten-page book, valid spreads begin at 0, 2, 4, 6, and 8. Page turns accept only a delta of +2 or -2 and cannot pass either end of the book.


## Miniature bins and map placement

`MiniatureCatalog` exposes reusable miniature types grouped into named bins. A participant selects a type by its stable ID, then `MapMiniatureBoard.Instantiate` creates a distinct instance with its own stable identity. `Place` adds that instance to a known SURPS map using coordinates in that map's own coordinate space; `Move` can reposition it or transfer it to another identified map; `GetPlacements` returns the map's placements in deterministic layer/identity order.

The board validates type, instance, and map references and rejects non-finite coordinates, duplicate placement, and attempts to move an unplaced instance. It does not flatten nested map data or alter the parent map's hosted-map placement.

`SceneSession` takes defensive copies of the caller-supplied entity action sets and actor capability sets during construction. Later mutation of those input collections cannot grant/revoke actions or capabilities inside a live session without an adjudicated state transition. Entity names/parent references and set entries are validated at the boundary; action definitions reject a null required-capability value. This protects the session revision as a meaningful version of its authoritative state. Snapshot restoration also validates the intent ledger before admitting it: pending intents must still reference a known actor, visible action-bearing entity, compatible capability, and effect-shaped arguments; decided intents must retain a reason, and committed intents must retain their actor/entity/action and adjudicator provenance. This prevents a hand-edited or corrupted snapshot from introducing a pending intent that the normal proposal path would never have admitted.

This is a selection-and-placement domain contract, not a commerce or ownership system. It does not yet provide tabletop drag/drop UI, terrain/grid snapping, collision or line-of-sight rules, multi-user conflict resolution, persistent storage, or a complete miniature inventory. A selected type is not a purchased miniature; a placed instance is not proof of paid entitlement.

## Important boundaries

Taking is not purchasing. The current lifecycle models scene possession by moving an object into an actor's inventory; it does not model a shop catalogue, payment, licence, title transfer, or durable ownership. A purchase workflow must establish entitlement through a separate trusted transaction authority before it makes an item available to take.

The current scene aggregate is in-memory. It does not yet provide durable persistence, concurrent transaction storage, physical hand tracking, renderer animation, book text/page assets, miniature catalogues, map placement constraints, or a complete inventory/equipment system. The referee/adjudicator remains responsible for deciding whether a proposed action is valid in the scenario. These limits are explicit rather than implied by a visual demonstration.

## Integration ownership

- **SURPS** owns scene entity identity, legal lifecycle transitions, paired-page state, observer projections, revision checks, and adjudicated intent records.
- **Experience host / FSM_Execution** owns session lifetime, durable storage, transport, authentication, and integration with a trusted purchase authority.
- **StoryBuilder** owns narrative continuity and visitor journey, not scene mutation.
- **Renderer / Visualize** own spatial representation and animation; they submit semantic actions rather than mutating SURPS state.
- **FSM_UserIO** owns input interpretation and accessibility across pointer, keyboard, controller, and future hand-tracking devices.

## Validation

`SceneSessionTests` covers take/place/open/close and forward/backward paired-page turns, invalid book transitions, authorization, stale revisions, and hierarchy-cycle rejection. This is an authoritative in-memory domain slice, not yet a complete interactive tabletop application.
