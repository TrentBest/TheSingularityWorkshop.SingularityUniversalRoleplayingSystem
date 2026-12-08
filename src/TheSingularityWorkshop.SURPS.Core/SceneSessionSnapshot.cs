namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>
/// Serializable state boundary for pausing and resuming an in-memory SURPS scene aggregate.
/// The trusted host owns durable storage, access control, and transactional writes.
/// </summary>
public sealed record SceneSessionSnapshot(
    Guid SessionId,
    long Revision,
    IReadOnlyList<SceneEntity> Entities,
    IReadOnlyList<SceneActor> Actors,
    IReadOnlyList<SceneAction> Actions,
    IReadOnlyList<SceneIntent> Intents);
