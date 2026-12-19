# First-person navigation boundary

**Status:** a tested browser-side navigation state module is implemented for the WebGPU shop preview. It is a local presentation/input model, not an FSM_UserIO adapter, authoritative player state, or production Workshop host.

## Implemented browser contract

The module at `docs/assets/shop-navigation.mjs` owns the preview's small navigation state:

- yaw-relative forward/strafe movement;
- normalized diagonal movement, so diagonal input does not increase speed;
- bounded frame delta to prevent large movement jumps after a stalled frame;
- independent X/Z collision resolution, preserving wall sliding;
- independent look rotation with bounded pitch;
- a normalized camera view direction;
- keyboard alias normalization and explicit input cleanup on blur;
- deterministic reset of position, orientation, and held keys.

The WebGPU page consumes this module for its current WASD/arrow and pointer-look controls. The module is deliberately renderer-independent and uses a caller-supplied collision predicate; it does not own world geometry, collision policy, raycasts, book focus, or scene identity.

## Verification

The Pages workflow runs `node --test tests/js/shop-navigation.test.mjs` and the existing Python page-contract tests. The browser tests cover:

1. yaw-relative movement and normalized diagonals;
2. frame-delta caps and independent collision-axis resolution;
3. independent look, pitch bounds, and unit-length view direction;
4. keyboard aliases, blur cleanup, and reset without stuck input.

These tests exercise the deterministic navigation model. They are not a browser/WebGPU device smoke test and do not establish accessibility or Quest hardware validation.

## Ownership and next integration

- **FSM_UserIO** owns semantic input contracts and modality-independent move/look/inspect intent.
- **The trusted host** owns participant identity, authorization, authoritative position/camera state, input lifetime, and the adapter from semantic intents to the active experience.
- **SURPS SceneSession** owns revision-checked roleplaying interactions and adjudication, not raw camera movement.
- **Renderer / Visualize** own the Workshop rendering path; the WebGPU preview remains a separate prototype.
- **Physics / world host** owns collision and physical interaction policy. This module only asks a supplied predicate whether a candidate X/Z point is blocked.

FSM_UserIO also provides a directly relevant upstream reference implementation at [`samples/FirstPersonInteractionHostSample`](https://github.com/TrentBest/FSM_UserIO/tree/development/samples/FirstPersonInteractionHostSample), pinned at development source revision `1e2f866e642fc5048eee1cc943afc1bed2e57a1f`. Its host sample demonstrates the same source-neutral move/look/inspect split, payload validation, host-owned player snapshot, and deterministic replay. It is the integration reference to adapt—not a dependency that the static Pages preview can execute. The published FSM_UserIO Alpha 1 package does not contain those expanded development-source contracts.

The SURPS .NET consumer proof now includes `NavigationProof.cs`, compiled against the exact FSM_UserIO development source by the Pages workflow. It demonstrates keyboard/touch convergence on `workshop.navigation.move`, independent `workshop.navigation.look`, proximity-gated `workshop.navigation.inspect`, bounded typed payloads, source-release behavior, deterministic replay, and the separation between host-owned player snapshots and SURPS `SceneSession` revision state. This closes a source-level contract proof gap, not the browser runtime bridge.

The next step is to replace the preview's direct DOM keyboard/pointer event interpretation with a real host adapter that consumes FSM_UserIO semantic envelopes and updates host-owned navigation state, then run browser and host integration evidence against the same movement/look/inspect lifecycle. Do not describe the current module as a completed browser-to-.NET transport or production Experience integration.
