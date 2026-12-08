# SURPS authoritative scene interaction proof

This proof establishes a deliberately small host-side contract. It is not a persistence engine, renderer, network protocol, rules engine, or replacement for FSM_UserIO.

## Authority boundary

- SceneSession owns authoritative entity relationships and a monotonically increasing scene revision for this in-memory proof.
- SceneProjection is observer-scoped. Entities marked non-player-visible are omitted; available actions are filtered by the observer's capabilities. Parent links to hidden entities are redacted so a visible child cannot disclose a private container or location identifier.
- A client submits a proposal against the revision it observed. A proposal never mutates the scene.
- The host rejects unknown actors, hidden/unavailable entities, undeclared actions, missing capabilities, invalid destinations, and stale revisions.
- An uncertain proposal remains pending until a referee adjudicates it. The adjudicator identity is retained on committed, rejected, and stale decisions so the host can persist a decision trail.
- Adjudication compares the proposal's expected revision with the current revision. A stale decision cannot commit over newer state.
- An accepted take changes the existing entity's parent relationship. It does not manufacture a replacement object. The scene revision advances exactly once.
- A take is rejected if its destination is the entity itself, one of its descendants, or has a malformed/cyclic parent chain. Rejection preserves the original relationship and scene revision.

## Walkthrough

The fixture contains one room, a counter, a knife, and a private inventory container. The player sees the knife and receives inspect and take because their actor has the required manipulate capability. The inventory container and world root are not included in the player projection.

Selecting take creates a pending intent. The knife remains on the counter until a referee accepts the proposal. Acceptance moves the same knife identity to the player's inventory and increments the revision. An intent based on the previous revision is stale and cannot overwrite the new state. A separate regression scenario attempts to move a room into its own nested inventory; adjudication rejects the cycle and leaves both the original parent and revision unchanged.

## Pause and resume boundary

A trusted host can capture `SceneSessionSnapshot` before pausing and restore it when resuming. The snapshot preserves the session ID, current revision, entity/actor/action definitions, and intent history, including pending adjudications. It is an aggregate transfer object, not a storage adapter: the host remains responsible for durable commits, authorization, conflict handling, and recovery policy.

## Deliberate limitations

This remains an in-memory aggregate, not durable storage. `SceneSessionSnapshot` captures the stable session identity, revision, scene definitions, and pending/decided intents; `SceneSession.Restore` validates and resumes that state without resetting identity or revision. The JSON round-trip regression proves the pause/resume boundary for this proof. A live host must still persist snapshots and adjudication/event provenance transactionally, authenticate adjudicators, and coordinate concurrent writers. The current capability check is intentionally narrow and does not replace scenario prerequisites, reachability, inventory capacity, line of sight, actor condition, or rule resolution. adjudicatorId is an audit field, not authentication; the host must authenticate it. No private referee facts are included in SceneProjection.

The contract is aligned with the existing FSM_UserIO semantic interaction envelope, Renderer stable entity/observation concepts, and Hermit's read-only observation boundary. Those integrations remain adapters to be implemented and tested; this proof does not claim they are already wired.

## Append-only event provenance boundary

`SceneSessionEventJournal` is the SURPS-owned in-memory semantic trace contract introduced alongside the pause/resume proof. Each entry carries a stable event ID, session ID, contiguous journal sequence, event type, source, actor, UTC timestamp, observed and resulting scene revisions, intent ID, explicit decision authority, outcome, and optional reason. The journal validates required provenance and restores only contiguous, unique, same-session history. Its snapshot is JSON-portable.

The journal is deliberately a host-composed companion to `SceneSession`, not yet an automatically coupled transaction. A trusted host must append the proposal event and adjudication result at the appropriate boundary, persist the event and resulting scene snapshot atomically, authenticate the source/actor/decision authority, serialize concurrent writers, and define recovery/replay policy. The current journal does not itself mutate or replay scene state, authenticate a claimed `human-referee` authority, or guarantee durable append-only storage. It records the authority asserted by its caller; it does not establish that authority.

This separation is intentional: SURPS defines the portable meaning and provenance fields; the host owns identity verification, transactional persistence, concurrency, and commit authority. The next integration gate is to bind journal appends to `SceneSession.Propose` / `Adjudicate` outcomes through a host adapter and prove atomic persistence/recovery without moving host responsibilities into the domain library.
