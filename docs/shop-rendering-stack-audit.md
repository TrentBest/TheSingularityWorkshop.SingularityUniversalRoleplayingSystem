# SURPS shop rendering-stack audit

**Status:** The first-person shop is a visible WebGPU prototype. It is **not yet a Renderer + Visualize consumer**. This audit is the migration contract for the next shop increment.

## Three.js check

The current `docs/game-store-fps.html` implementation initializes the browser's WebGPU API directly and builds its own triangle stream, buffers, shader module, render pipeline, and draw submission. Its only local module import is the shop navigation helper. The inspected shop source contains no Three.js import or Three.js API usage.

That is good news for the dependency boundary, but it is not yet the desired Workshop architecture. Direct WebGPU is still a one-off graphics implementation. The shop must not grow a private renderer just because it avoids Three.js.

## What is actually connected today

| Layer | Current shop state | Honest claim |
| --- | --- | --- |
| SURPS | Economy catalog projection, sourcebook identities, local selection/staging | Owns shop content and experience interactions |
| Geometry | Hand-authored box/triangle blockouts in the shop page | Illustrative display geometry only |
| Browser graphics | Direct WebGPU device, shader, pipeline, buffers, and draw calls | Standalone WebGPU proof |
| Renderer | Not called by the shop page | No Event Horizon, observer policy, or Renderer RenderFrame drives this shop |
| Visualize | Not called by the shop page | No Visualize scene/resource/backend path drives this shop |
| Host composition | Static Pages page | No AnyApp/FSM_COS runtime composition claim |

## Sibling contracts to consume

- **Renderer** owns observer context, Event Horizon/bucket policy, representation selection, visibility, and the platform-neutral `RenderFrame` / draw-command boundary. It must remain graphics-API independent. See [GPU Boundary](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/GPU_BOUNDARY.md), [Observer/Frame/Bucket Contract](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/OBSERVER_FRAME_BUCKET_CONTRACT.md), and [Renderer issue #38](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/38).
- **Visualize** owns image manifestation, visual resources, materials/geometry realization, retained outputs, composition, and backend execution. Its scene snapshot and frame contracts are separate from Renderer policy. See [Environment and Scene Composition](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/blob/development/docs/ENVIRONMENT_AND_SCENE_COMPOSITION.md), [Visualizer Architecture](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/blob/development/docs/ARCHITECTURE.md), and [Visualize issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49).
- **FSM_API / host composition** own scheduling, lifecycle, artifact resolution, capability composition, and the trusted runtime boundary. A static Pages page cannot claim those responsibilities.

The Visualize Soldier Field browser WebGPU lab is a useful implementation reference: it consumes a deterministic manifest generated from Renderer policy and uses that policy to select browser-side workloads. Its own documentation explicitly limits the claim; it is not yet a complete live Renderer bucket scheduler or production host integration.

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

1. **Make the shop scene declarative.** Replace page-local geometry construction as the source of scene truth with stable, experience-owned scene/entity identities, transforms, geometry/material references, and explicit revisions. Keep Economy product identity separate from visual representation identity.
2. **Prove Renderer policy at build time first.** Generate a deterministic observer/representation manifest from the real Renderer contracts and exact Renderer source revision. The browser may consume this verified manifest as an interim bridge, following the Soldier Field pattern; it must not reimplement Renderer policy in JavaScript.
3. **Close the Renderer-to-Visualize frame adapter.** Reuse the sibling adapter work and pass real Renderer frame data into Visualize's scene/frame/resource contracts. Preserve source, observer, bucket, and resource revisions; reject stale or incomplete data.
4. **Move visual realization into Visualize.** Geometry/material mapping, retained outputs, composition, and backend execution belong there. Browser WebGPU may be a host backend, not the architecture or the scene model.
5. **Compose through the Workshop host.** Resolve versioned MicroBundle artifacts and dependencies through the repository/host/FSM_COS path. Pages remains a useful visible proving ground, not the authority for runtime composition.
6. **Scale the experience.** Add true spatial depth, richer architecture, light/shadow, atmospheric volumes, interactive displays, and Event Horizon-specific detail. Keep physical truth in Physics/domain owners; visual blockouts never become authoritative models or inventory.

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
