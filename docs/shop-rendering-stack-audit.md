# SURPS shop rendering-stack audit

**Status:** The walkable shop now has a second, Renderer-backed WebGPU proof page at `game-store-renderer.html`. Pages generates its frame from the SURPS scene projection through Renderer `ObserverRepresentationPolicy` → `RenderSceneSnapshot` → `RenderFrame` → Visualize `RendererFrameAdapter` → `VisualizerFrameSubmissionExporter`; the browser validates the exported envelope and submits it through Visualize's own WebGPU backend. The original `game-store-fps.html` remains the richer standalone WebGPU prototype while the new path is proven and expanded.

The original `game-store-fps.html` remains the standalone WebGPU prototype and does **not yet consume that shared pipeline**; the companion catalogue-scene proof and the new `game-store-renderer.html` are separate, explicit integration proofs. This preserves the richer prototype while the Renderer-backed page is exercised independently.

## Three.js check

The current `docs/game-store-fps.html` implementation initializes the browser's WebGPU API directly and builds its own triangle stream, buffers, shader module, render pipeline, and draw submission. Its only local module import is the shop navigation helper. The inspected shop source contains no Three.js import or Three.js API usage.

That is good news for the dependency boundary, but it is not yet the desired Workshop architecture. Direct WebGPU is still a one-off graphics implementation. The shop must not grow a private renderer just because it avoids Three.js.

## What is actually connected today

| Layer | Current shop state | Honest claim |
| --- | --- | --- |
| SURPS | Economy catalog projection, sourcebook identities, local selection/staging | Owns shop content and experience interactions |
| Geometry | SURPS-owned cuboid scene resources and sourcebook display placements in the exported frame; original prototype still has local blockouts | The Renderer-backed page consumes source-pinned scene geometry, not page-generated book meshes |
| Browser graphics | Visualize browser decoder + Visualize-owned WebGPU backend; host supplies device, canvas context, and live view matrices | Actual Visualize backend submits ordered, depth-tested indexed commands |
| Renderer | Builds a source- and observer-provenanced frame using the real ObserverRepresentationPolicy and RenderSceneSnapshot | 206 sourcebook display instances plus 20 shop-architecture entities; policy selection is captured at the entry observer |
| Visualize | RendererFrameAdapter + VisualizerFrameSubmissionExporter + browser-submission decoder + browser WebGPU backend | Typed geometry/material resources and backend execution are Visualize-owned |
| Host composition | Static Pages host loads the generated immutable frame and updates camera view matrices | No AnyApp/FSM_COS runtime composition, live server session, or dynamic Renderer reevaluation claim yet |

## Sibling contracts to consume

- **Renderer** owns observer context, Event Horizon/bucket policy, representation selection, visibility, and the platform-neutral `RenderFrame` / draw-command boundary. It must remain graphics-API independent. See [GPU Boundary](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/GPU_BOUNDARY.md), [Observer/Frame/Bucket Contract](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/OBSERVER_FRAME_BUCKET_CONTRACT.md), and [Renderer issue #38](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/38).
- **Visualize** owns image manifestation, visual resources, materials/geometry realization, retained outputs, composition, and backend execution. Its scene snapshot and frame contracts are separate from Renderer policy. See [Environment and Scene Composition](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/blob/development/docs/ENVIRONMENT_AND_SCENE_COMPOSITION.md), [Visualizer Architecture](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/blob/development/docs/ARCHITECTURE.md), and [Visualize issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49).
- **FSM_API / host composition** own scheduling, lifecycle, artifact resolution, capability composition, and the trusted runtime boundary. A static Pages page cannot claim those responsibilities.

The CPU/SVG reference at [catalogue-driven shop scene](catalogue-driven-shop-scene.md) remains intact. The new walkable browser proof extends the same ownership chain: SceneSession participant projection → SURPS layout + environment entities → Renderer ObserverRepresentationPolicy → RenderSceneSnapshot → observer-provenanced RenderFrame → Visualize RendererFrameAdapter → VisualizerFrame → VisualizerFrameSubmissionExporter → validated `visualize.browser-submission.v1` → Visualize WebGPU backend. The export contains 226 ordered commands (206 sourcebook display instances and 20 architecture entities), shared cuboid geometry, typed category materials, and source/observer provenance. The browser host supplies and updates the view/projection matrices; Visualize owns decoding, resource resolution, GPU buffer/pipeline lifecycle, and indexed submission.

The Visualize Soldier Field browser WebGPU lab is a useful separate implementation reference: it consumes a deterministic manifest generated from Renderer policy and uses that policy to select browser-side workloads. Its own documentation explicitly limits the claim; it is not yet a complete live Renderer bucket scheduler or production host integration.

## Target shop pipeline

```text
SURPS shop + Economy catalog + experience-owned scene identities
                         |
                         v
            source-pinned scene snapshot
                         |
                         v
      Renderer: observer / Event Horizon / buckets
                         |
                         v
       platform-neutral RenderFrame + provenance
                         |
                         v
     Visualize: resources / geometry / materials /
          retained bucket outputs / composition
                         |
                         v
          host-selected presentation backend
             |                         |
             v                         v
       browser WebGPU             native / VR host
```

The arrows are integration work, not a claim that the complete pipeline exists today. In particular, Renderer and Visualize have a documented adapter seam; the shop must not invent a competing frame schema or move Visualize resource ownership into SURPS.

## Migration sequence

1. **Unify and enrich the scene.** The walkable frame now consumes the canonical catalogue-digest-pinned layout, stable display-instance identities, and a bounded set of SURPS-owned architecture entities. The CPU/SVG reference remains the regression oracle.
2. **Keep Renderer policy authoritative.** The build-time exporter currently drives every environment/display entity through `ObserverRepresentationCoordinator.Evaluate` directly, using a dedicated named bucket per entity and Event Horizon, the pinned SURPS projection revision, and the captured visitor observer revision. It retains each refresh ticket until the corresponding frame has passed through the Renderer adapter and Visualize browser-submission exporter; only then does it complete the bucket refresh. It creates the frame through Renderer’s explicit `ObserverPresentationRequest` → `ObserverPresentationFrame` boundary, binding the request to the exact source revision, coordinate frame, spatial unit, visitor identity, and visible/natural-opaque mode. **This is not yet the composed `ObserverRepresentationPipeline.Evaluate` path.** The direct coordinator call bypasses authoritative tuple validation, candidate-map coverage, multidimensional candidate selection against a minimum profile/resource budget, and candidate/correctness-floor promotion. The sample does not yet provide defensible per-subject candidate profiles, cost estimates, budgets, and observation signals; those inputs must be supplied explicitly before replacing the call. Do not fabricate measured costs or silently fall back to direct coordinator evaluation when a candidate is infeasible. This proves a deterministic coordinator-to-export lifecycle, not a live moving-observer loop: the browser camera can still move independently and Renderer representation choices are not reevaluated as the visitor moves. The next runtime seam is a trusted host that supplies fresh observer revisions and complete pipeline inputs, prepares changed bucket output, and publishes a new frame only after its refresh tickets complete.
3. **Preserve the Visualize boundary.** The existing RendererFrameAdapter now feeds VisualizerFrameSubmissionExporter; its optional observer provenance survives browser validation and appears in backend diagnostics. The page consumes Visualize's existing browser-submission decoder and WebGPU backend rather than implementing its own shaders, geometry buffers, or draw calls.
4. **Complete the live experience handoff.** Move from a build-time frame artifact to a host-owned live scene/observer session, then connect Physics locomotion/collision and diegetic interactions. No page-side policy copy.
5. **Compose through the Workshop host.** Resolve versioned MicroBundle artifacts and dependencies through the repository/host/FSM_COS path. The Pages build checks out sibling development sources and generates the CPU and browser proofs; that is not the same as a composed runtime.
6. **Scale the experience.** Add source-backed book cover/texture resources, richer architecture, light/shadow, atmospheric volumes, inspection interactions, and Event Horizon-specific resource/detail variants. Keep physical truth in Physics/domain owners; visual blockouts never become authoritative models or inventory.

## Guardrails and acceptance

- No Three.js, Unity, or third-party scene engine as a shortcut or adapter.
- No SURPS-owned duplicate of Renderer observer policy, Visualize scene/resource contracts, or host composition.
- Renderer remains graphics-API independent; Visualize remains separate from story, rules, catalog, and physical authority.
- Every generated manifest/artifact records exact source revisions and is deterministic under repeat generation.
- Keep an honest distinction between CPU/SVG reference output, browser WebGPU execution, software Vulkan proof, and physical-GPU performance.
- The shop remains first-person and diegetic; accessible controls and a paper-first fallback remain available.
- Work on `development`; preserve `master`; no NuGet publication.

## Coordination

The parent experience and commerce journey remain tracked in [SURPS issue #18](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/18). Reuse [Renderer issue #38](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/38) and [Visualize issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49) rather than opening duplicate sibling work.

## Expanded four-department shop and cover/attendant gates (2026-12-21)

The SURPS layout generator now places one canonical catalogue book display on one of four department walls (left/right/front/back), records its outward-facing direction, and binds the six SURPS-owned books to the exact `coverPath` values declared by `.surps/participation.json`. The generator fails if a declared SURPS cover asset is missing. The C# Renderer export consumes the facing value and rotates each book display outward; the floor is expanded to approximately 23.5m × 25m with four perimeter shelving runs and two central aisle-side shelves. The game table is enlarged, and a checkout counter/register plus a visible Digiten fixture have been added.

This is an architectural and identity milestone, not a completed shop transaction or character-animation milestone:
- Visualize v1 currently supports geometry and flat-color material resources only. It does not yet carry/sample image textures. The six cover SVGs are bound to canonical display records, but the browser WebGPU frame does not yet show their image pixels on the book faces. Visualize owns the missing texture resource/upload/sampling contract; tracked in [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62).
- The Digiten is currently a scene fixture composed from scene geometry. Pose selection/playback must consume the Gestures-owned contract; related owner discussions are in [Gestures #42](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/issues/42) and [Gestures #44](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/issues/44). No live gesture tracking or pose playback is claimed.
- Checkout is currently only a visible register fixture. Basket state, purchase authority, and receipt remain separate from this scene projection and must be integrated through Economy before any checkout is represented as functional.

The current renderer-backed Pages workflow validates the generated four-wall layout and expanded frame. A successful Pages deployment still does not establish visual browser verification or texture/gesture/checkout functionality.

## Runtime source artifact checkpoint (2026-12-30)

SURPS Core exposes `WalkableShopRuntimeSceneArtifact.Create(...)` as a source-owned join needed before a host can consume the shop at runtime. It binds:

- the exact `SceneSessionSnapshot.SessionId` and revision;
- the participant-scoped `SceneSession.Observe(actorId)` projection and observer identity;
- the expected SURPS source revision;
- the exact SHA-256 of the canonical catalogue bytes and the matching generated layout;
- stable display-instance IDs, canonical book IDs, wall/facing, metre placement and bounds, plus declared inspect/take affordances and optional cover asset paths.

Creation rejects source-revision or catalogue-digest mismatches, duplicate/incomplete book and scene identities, missing participant-visible entities, missing inspect/take authorization, unauthorized extra layout affordances, and invalid/out-of-bounds coordinates. It also rejects a session revision change observed between projection capture and aggregate snapshot capture. `IsCurrent(...)` checks the session identity/revision, observer projection, and catalogue digest before reuse.

The artifact now defensively owns its collection state: the display-instance collection and each instance's affordance collection are exposed through read-only wrappers, not mutable arrays behind `IReadOnlyList` interfaces. A consumer cannot cast the returned collections to `IList<T>` and replace entries or affordances. Regression coverage verifies both mutation attempts fail with `NotSupportedException`.

This is deliberately a **semantic/layout source artifact**, not a renderer-ready resource provider or a complete render snapshot. It does not contain camera/view state, Renderer candidate profiles or budgets, geometry/material resource implementations, collision truth, host interaction state, or a live AnyApp composition. The walkable exporter still has its documented direct-coordinator gap and sample-local `VisualizerResourceCatalog`; neither is repaired by the artifact alone.

The immutable-collection hardening is on `development` at commit `227a258942f64f43e28e9afef4e931dd50263008`. Exact-head .NET, CiAi, and Pages workflow outcomes are pending; the preceding revision's workflows are not evidence for this new commit.

Next integration work is to let a trusted host combine this source artifact with an actual source-owned geometry/material/resource resolver and domain-supported Renderer observation/candidate inputs. Until then, preserve the existing deterministic CPU/SVG and build-time browser proofs and do not claim a live observer-policy loop.
