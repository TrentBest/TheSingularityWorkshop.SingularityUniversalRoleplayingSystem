# Authoritative scene interaction proof

## Purpose

This proof demonstrates a small, explicit SURPS-owned scene authority. It is not a full game runtime, physics engine, durable event store, or authentication service.

## Implemented boundary

\`SceneSession\` owns stable scene identity, participant capabilities, visible scene projection, revision-checked interaction proposals, adjudication outcomes, and the resulting in-memory scene mutation. The renderer observes a projection and submits semantic intent; it does not mutate scene state.

The current lifecycle demonstrates object take/place and book open/close/paired-page-turn. Each `SceneAction` declares a SURPS-owned `SceneActionEffect`; the action ID is an opaque semantic routing identity, not a behavior switch. `SceneSession.Propose` validates the declared effect's required destination/page data and current entity state, while `Adjudicate` applies that effect only when the intent remains pending and its expected revision matches the current scene revision. Invalid, unauthorized, stale, and cycle-forming operations fail closed. The effect is captured and restored with the scene snapshot; older snapshots that omit it restore as `None` rather than acquiring an inferred consequence.

## Pause and resume

A trusted host can capture \`SceneSessionSnapshot\` before pausing and restore it later. The snapshot retains the stable session identity, revision, scene definitions, and pending/decided intents; \`SceneSession.Restore\` validates and resumes that state without resetting identity or revision. JSON round-trip regression tests prove this pause/resume boundary.

This remains an in-memory aggregate, not durable storage. The current capability check is intentionally narrow and does not replace scenario prerequisites, reachability, inventory capacity, line of sight, actor condition, or rule resolution. \`AdjudicatorId\` is an audit field, not authentication; the host must authenticate it. No private referee facts are included in \`SceneProjection\`.

The contract is aligned with the existing FSM_UserIO semantic interaction envelope, Renderer stable entity/observation concepts, and Hermit's read-only observation boundary. A source-level consumer proof now uses the actual FSM_UserIO development `SemanticInteraction` envelope to carry a book-action proposal into a SURPS host adapter. The adapter checks participant/session binding, proximity, payload schema, and intent/action mapping before calling `SceneSession.Propose`; the referee still adjudicates separately. See [SURPS × FSM_UserIO semantic interaction proof](../samples/SurpsUserIoInteractionProof/README.md). This is a compile/run integration proof only: the browser FPS page still uses local raw-key/pointer handling and is not yet wired to this .NET adapter.

## Append-only event provenance boundary

\`SceneSessionEventJournal\` is the SURPS-owned in-memory semantic trace contract. Each entry carries a stable event ID, session ID, contiguous journal sequence, event type, source, acting participant, optional adjudicator identity, UTC timestamp, observed and resulting scene revisions, intent ID, explicit decision authority, outcome, and optional reason. For adjudication events, the acting participant remains the intent's actor; the adjudicator is recorded separately rather than being mislabeled as the actor. The journal validates required provenance and restores only contiguous, unique, same-session history. Its snapshot is JSON-portable.

The journal now provides \`AppendProposal(IntentResult, ...)\` and \`AppendAdjudication(IntentResult, ...)\` helpers. These accept the actual result objects returned by \`SceneSession.Propose\` and \`SceneSession.Adjudicate\`, respectively, and derive the acting participant, intent identity, revision pair, status outcome, and decision reason from that result. Adjudication events additionally preserve the adjudicator identity in its own field. The helpers reject results from the wrong lifecycle stage. This reduces the opportunity for a host adapter to accidentally journal a status, actor, or revision that differs from the domain result, while keeping participant agency distinct from referee authority.

The caller still supplies event source, timestamp, and the asserted decision authority for adjudication. That authority is recorded, not authenticated. The generic \`Append(SceneSessionEventDraft)\` remains available for explicit integrations and restoration tooling.

This is a semantic adapter convenience, not an automatically coupled transaction. A trusted host must append the proposal event and adjudication result at the appropriate boundary, persist the event and resulting scene snapshot atomically, authenticate the source/actor/decision authority, serialize concurrent writers, and define recovery/replay policy. The current journal does not itself mutate or replay scene state, authenticate a claimed \`human-referee\` authority, or guarantee durable append-only storage.

The next integration gate is a host-owned adapter that coordinates \`SceneSession\` mutations with durable event and snapshot persistence under one transaction, then proves crash recovery and concurrent-writer behavior without moving host responsibilities into the SURPS domain library.
\n\n## FSM_UserIO source-level consumer proof\n\nThe `samples/SurpsUserIoInteractionProof` consumer uses the expanded FSM_UserIO development source, not the published Alpha 1 package. It preserves the semantic intent, correlation ID, participant/session context, observation, expression, and opaque application payload. The host validates the interaction before forwarding it to SURPS. SURPS owns entity/action/capability/revision validation and proposal/adjudication; it does not receive raw browser key codes or trust a source label as authentication.\n\nThe Pages workflow checks out FSM_UserIO `development`, records its exact SHA as `FSM_USERIO_SOURCE_REVISION`, and runs the proof. This demonstrates a real source-level adapter boundary, not browser transport, durable storage, authenticated identity, or a live referee service.