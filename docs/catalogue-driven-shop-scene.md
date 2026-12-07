# SURPS catalogue-driven shop scene

This exhibit closes the first real scene-data handoff for the sourcebook shop. It is generated from the canonical SURPS book registry projection; it does not create a second catalogue or assign book identities from artwork.

## Proven path

1. .surps/rulebook-backlog.json remains the identity authority. The Pages build verifies docs/assets/game-store-catalog.json against that source before scene generation.
2. SceneSession validates an acyclic parent graph (while allowing a self-parented world root) and creates an authoritative, revisioned shop-floor projection. Each visible book retains its canonical book ID and an inspect affordance; the visitor sees only the participant-facing projection.
3. Renderer receives a RenderSceneSnapshot containing one stable entity per observed book, source-owned geometry/material resource IDs, the shop coordinate frame, and the source revision. It creates the immutable RenderFrame.
4. Visualize's RendererFrameAdapter maps that frame to VisualizerFrame, preserving entity identity, resource mapping, command order, representation, and source provenance.
5. Visualizer validates the referenced resources and submits the adapted frame to SvgVisualizerBackend. The output is a generated CPU/static SVG plus a JSON manifest mapping every catalogue book to its scene entity and resources.

## Generated evidence

- Catalogue-driven shop scene: assets/generated/surps-catalogue-shop.svg
- Scene identity and resource manifest: assets/generated/surps-catalogue-shop.manifest.json
- Canonical shop catalogue: assets/game-store-catalog.json

The proof intentionally uses the Interactive representation because every sourcebook is presented at the shop shelf's near-field inspection distance. It does not reinterpret SURPS content LOD as Renderer observer-distance LOD.

## Scope and limits

This sample is authored as a SURPS-owned, catalogue-driven Renderer → Visualize integration proof, rather than treating the generic Visualize tactical-map fixture as a SURPS scene. Exact-head Pages run 47767268303 succeeded at SURPS revision d8d4eef3. It emitted 103 ordered draw commands, 104 typed resources, and an SVG plus manifest with exact SURPS/Renderer/Visualize/dependency commit IDs. CiAi evidence run 47767268065 also passed. The Pages deploy job was skipped; the public route remains unverified. The output is a bounded CPU/static SVG artifact. It is not GPU execution, a walkable 3D shop, a live spatial input host, checkout, stock, ownership, multiplayer, or durable session persistence. The browser shop remains the interactive catalogue/tabletop-draft experience; this generated scene is its inspectable rendering proof.

The proof uses the current development source projects for Renderer and Visualize, plus the shared development dependencies. The manifest records the exact SURPS, Renderer, Visualize, FSM_API, ProtocolAi, and MicroBundleDomain source commits used for that artifact. Deployment remains a separate explicit action.
