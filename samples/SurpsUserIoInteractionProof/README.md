# SURPS × FSM_UserIO semantic interaction proof

This compile/run consumer demonstrates the first-person shop's intended semantic boundary using the actual FSM_UserIO development-source envelope and SURPS `SceneSession`.

## Run

Clone/check out FSM_UserIO `development` at `dependencies/FSM_UserIO`, then run:

```powershell
dotnet run --project samples/SurpsUserIoInteractionProof/SurpsUserIoInteractionProof.csproj --configuration Release -- --self-test
```

The Pages workflow checks out FSM_UserIO `development`, records its exact commit SHA, and runs this proof as part of artifact validation. The published FSM_UserIO Alpha 1 package exposes only `SemanticIntent`; this sample deliberately references the expanded development source.

## What is proved

- A source adapter expresses a host-interpreted action as `SemanticInteraction`, preserving the application-owned intent, correlation ID, participant/session context, source observation, expression, and opaque payload schema.
- The SURPS consumer host validates participant/session binding, proximity, payload media type/schema, and intent-to-action mapping before calling `SceneSession.Propose`.
- SURPS validates actor capability, entity/action availability, action arguments, and expected revision.
- A proposal does not mutate the scene. A separate referee adjudication commits the book take/open effect and advances the scene revision.
- Stale revisions and mismatched session identity fail closed.

## Ownership boundary

| Concern | Owner |
|---|---|
| Source observation and source-neutral semantic envelope | FSM_UserIO |
| Keyboard/touch/pointer mapping and browser/device lifecycle | Source adapter / host |
| Participant authentication, proximity, payload policy, authorization, camera/player state | Trusted host |
| Book identity, available actions, actor capabilities, revision checks, proposal and adjudication semantics | SURPS `SceneSession` |
| Rendering and visible scene projection | Renderer / Visualize / host |
| Narrative place, scene, beat identity and continuity | StoryBuilder |

The sample is a source-level consumer proof, not a browser runtime integration, a device driver, an authorization service, or durable persistence. The current Pages FPS blockout still handles its browser keys/pointer locally; it is not yet connected to this .NET adapter. Do not treat the sample's source labels as authenticated identity or `FeedbackKind.Accepted` as a committed action.

## Evidence

The Pages workflow records `FSM_USERIO_SOURCE_REVISION` and executes this proof against that exact checked-out development commit. It does not publish NuGet or modify FSM_UserIO.
