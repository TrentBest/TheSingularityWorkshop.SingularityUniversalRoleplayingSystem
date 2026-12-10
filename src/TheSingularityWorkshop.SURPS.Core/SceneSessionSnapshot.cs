namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>
/// JSON-portable state boundary for pausing and resuming an in-memory SURPS scene aggregate.
/// Collections use arrays on the wire; the aggregate reconstructs its set semantics on restore.
/// The trusted host owns durable storage, access control, and transactional writes.
/// </summary>
public sealed record SceneSessionSnapshotEntity(
    string Id, string Name, string ParentId, string[] AvailableActionIds,
    bool IsPlayerVisible, bool IsOpen, int CurrentPage, int PageCount);

public sealed record SceneSessionSnapshotActor(
    string Id, string InventoryContainerId, string[] Capabilities);

public sealed record SceneSessionSnapshotAction(string Id, string RequiredCapability, bool RequiresReferee, SceneActionEffect Effect = SceneActionEffect.None);

public sealed record SceneSessionSnapshot(
    Guid SessionId,
    long Revision,
    IReadOnlyList<SceneSessionSnapshotEntity> Entities,
    IReadOnlyList<SceneSessionSnapshotActor> Actors,
    IReadOnlyList<SceneSessionSnapshotAction> Actions,
    IReadOnlyList<SceneIntent> Intents);
