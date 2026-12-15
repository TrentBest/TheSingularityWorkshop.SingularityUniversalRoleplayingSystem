namespace TheSingularityWorkshop.SURPS.Core;

public sealed record SceneEntity(string Id, string Name, string ParentId, IReadOnlySet<string> AvailableActionIds, bool IsPlayerVisible = true, bool IsOpen = false, int CurrentPage = 0, int PageCount = 0);
public sealed record SceneActor(string Id, string InventoryContainerId, IReadOnlySet<string> Capabilities);
public enum SceneActionEffect { None, TakeIntoInventory, PlaceAtDestination, OpenBook, CloseBook, TurnBookSpread }

public sealed record SceneAction(string Id, string RequiredCapability, bool RequiresReferee = true, SceneActionEffect Effect = SceneActionEffect.None);

public enum IntentStatus { PendingAdjudication, Committed, Rejected, Stale }

public sealed record SceneIntent(Guid Id, string ActorId, string EntityId, string ActionId, string? DestinationEntityId,
    long ExpectedRevision, IntentStatus Status, string? DecisionReason = null, string? AdjudicatorId = null, int? PageDelta = null);
public sealed record ObservedEntity(string Id, string Name, string? ParentId, IReadOnlyList<string> AvailableActions, bool IsOpen = false, int CurrentPage = 0, int PageCount = 0);
public sealed record SceneProjection(long Revision, string ObserverId, IReadOnlyList<ObservedEntity> Entities);
public sealed record IntentResult(SceneIntent Intent, long CurrentRevision);

/// <summary>
/// Minimal authoritative scene aggregate. Renderers receive projections and adapters submit proposals;
/// neither receives a mutation API. Durable storage and transport remain host responsibilities.
/// </summary>
public sealed class SceneSession
{
    private readonly Dictionary<string, SceneEntity> _entities;
    private readonly Dictionary<string, SceneActor> _actors;
    private readonly Dictionary<string, SceneAction> _actions;
    private readonly Dictionary<Guid, SceneIntent> _intents = [];

    public SceneSession(IEnumerable<SceneEntity> entities, IEnumerable<SceneActor> actors,
        IEnumerable<SceneAction> actions, long initialRevision = 0, Guid? sessionId = null)
    {
        if (initialRevision < 0) throw new ArgumentOutOfRangeException(nameof(initialRevision));
        SessionId = sessionId ?? Guid.NewGuid();
        if (SessionId == Guid.Empty) throw new ArgumentException("Session identity must be non-empty.", nameof(sessionId));
        var entityIndex = UniqueById(entities, x => x.Id, nameof(entities));
        _entities = entityIndex.ToDictionary(pair => pair.Key, pair =>
        {
            var entity = pair.Value;
            RequireText(entity.Name, "Entity names", nameof(entities));
            RequireText(entity.ParentId, "Parent IDs", nameof(entities));
            return entity with { AvailableActionIds = CopySet(entity.AvailableActionIds, nameof(entities)) };
        }, StringComparer.Ordinal);

        var actorIndex = UniqueById(actors, x => x.Id, nameof(actors));
        _actors = actorIndex.ToDictionary(pair => pair.Key, pair =>
        {
            var actor = pair.Value;
            RequireText(actor.InventoryContainerId, "Inventory container IDs", nameof(actors));
            return actor with { Capabilities = CopySet(actor.Capabilities, nameof(actors)) };
        }, StringComparer.Ordinal);

        _actions = UniqueById(actions, x => x.Id, nameof(actions));
        foreach (var action in _actions.Values)
        {
            if (action.RequiredCapability is null)
                throw new ArgumentException($"Action '{action.Id}' has a null required capability.", nameof(actions));
            if (!Enum.IsDefined(action.Effect))
                throw new ArgumentException($"Action '{action.Id}' has an unknown effect.", nameof(actions));
        }
        Revision = initialRevision;
        foreach (var entity in _entities.Values)
        {
            if (entity.PageCount < 0 || entity.CurrentPage < 0 || entity.CurrentPage % 2 != 0 || (entity.PageCount == 0 && (entity.IsOpen || entity.CurrentPage != 0)) || (entity.PageCount > 0 && (entity.PageCount < 2 || entity.PageCount % 2 != 0 || entity.CurrentPage > entity.PageCount - 2)))
                throw new ArgumentException($"Entity '{entity.Id}' has invalid paired-page state.", nameof(entities));
            if (!_entities.ContainsKey(entity.ParentId))
                throw new ArgumentException($"Entity '{entity.Id}' references missing parent '{entity.ParentId}'.", nameof(entities));
            foreach (var actionId in entity.AvailableActionIds)
                if (!_actions.ContainsKey(actionId))
                    throw new ArgumentException($"Entity '{entity.Id}' references unknown action '{actionId}'.", nameof(entities));
        }
        ValidateParentGraph();
        foreach (var actor in _actors.Values)
            if (!_entities.ContainsKey(actor.InventoryContainerId))
                throw new ArgumentException($"Actor '{actor.Id}' references missing inventory container.", nameof(actors));
    }

    public Guid SessionId { get; }
    public long Revision { get; private set; }
    public IReadOnlyCollection<SceneIntent> Intents => _intents.Values.OrderBy(x => x.Id).ToArray();

    /// <summary>Captures the complete in-memory aggregate state for a trusted host to persist.</summary>
    public SceneSessionSnapshot CaptureSnapshot() => new(
        SessionId,
        Revision,
        _entities.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new SceneSessionSnapshotEntity(x.Id, x.Name, x.ParentId,
                x.AvailableActionIds.Order(StringComparer.Ordinal).ToArray(), x.IsPlayerVisible, x.IsOpen, x.CurrentPage, x.PageCount))
            .ToArray(),
        _actors.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new SceneSessionSnapshotActor(x.Id, x.InventoryContainerId,
                x.Capabilities.Order(StringComparer.Ordinal).ToArray()))
            .ToArray(),
        _actions.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new SceneSessionSnapshotAction(x.Id, x.RequiredCapability, x.RequiresReferee, x.Effect))
            .ToArray(),
        _intents.Values.OrderBy(x => x.Id).ToArray());

    /// <summary>Restores a validated aggregate snapshot without changing its identity or revision.</summary>
    public static SceneSession Restore(SceneSessionSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.SessionId == Guid.Empty) throw new ArgumentException("Snapshot session identity must be non-empty.", nameof(snapshot));
        ArgumentNullException.ThrowIfNull(snapshot.Entities);
        ArgumentNullException.ThrowIfNull(snapshot.Actors);
        ArgumentNullException.ThrowIfNull(snapshot.Actions);
        ArgumentNullException.ThrowIfNull(snapshot.Intents);

        var entities = snapshot.Entities.Select(x => new SceneEntity(
            x.Id, x.Name, x.ParentId, (x.AvailableActionIds ?? []).ToHashSet(StringComparer.Ordinal),
            x.IsPlayerVisible, x.IsOpen, x.CurrentPage, x.PageCount));
        var actors = snapshot.Actors.Select(x => new SceneActor(
            x.Id, x.InventoryContainerId, (x.Capabilities ?? []).ToHashSet(StringComparer.Ordinal)));
        var actions = snapshot.Actions.Select(x => new SceneAction(x.Id, x.RequiredCapability, x.RequiresReferee, x.Effect));
        var session = new SceneSession(entities, actors, actions, snapshot.Revision, snapshot.SessionId);
        foreach (var intent in snapshot.Intents)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ValidateRestoredIntent(intent, session, nameof(snapshot));
            if (!session._intents.TryAdd(intent.Id, intent))
                throw new ArgumentException($"Snapshot contains duplicate intent '{intent.Id}'.", nameof(snapshot));
        }
        return session;
    }

    private static void ValidateRestoredIntent(SceneIntent intent, SceneSession session, string parameter)
    {
        if (intent.Id == Guid.Empty)
            throw new ArgumentException("Snapshot intent identity must be non-empty.", parameter);
        if (!Enum.IsDefined(intent.Status))
            throw new ArgumentException($"Snapshot intent '{intent.Id}' has an unknown status.", parameter);
        if (intent.ExpectedRevision < 0)
            throw new ArgumentException($"Snapshot intent '{intent.Id}' has a negative expected revision.", parameter);
        if (intent.AdjudicatorId is not null && string.IsNullOrWhiteSpace(intent.AdjudicatorId))
            throw new ArgumentException($"Snapshot intent '{intent.Id}' has a blank adjudicator identity.", parameter);

        if (intent.Status == IntentStatus.PendingAdjudication)
        {
            if (intent.AdjudicatorId is not null)
                throw new ArgumentException($"Pending intent '{intent.Id}' cannot already have an adjudicator.", parameter);
            if (!session._actors.TryGetValue(intent.ActorId, out var actor) ||
                !session._entities.TryGetValue(intent.EntityId, out var entity) ||
                !session._actions.TryGetValue(intent.ActionId, out var action) ||
                !entity.AvailableActionIds.Contains(intent.ActionId) ||
                (action.RequiredCapability.Length > 0 && !actor.Capabilities.Contains(action.RequiredCapability)))
                throw new ArgumentException($"Pending intent '{intent.Id}' does not reference an available actor, entity, action, and capability.", parameter);

            var validArguments = action.Effect switch
            {
                SceneActionEffect.TakeIntoInventory or SceneActionEffect.PlaceAtDestination =>
                    !string.IsNullOrWhiteSpace(intent.DestinationEntityId) &&
                    session._entities.ContainsKey(intent.DestinationEntityId),
                SceneActionEffect.TurnBookSpread =>
                    intent.DestinationEntityId is null && intent.PageDelta is 2 or -2,
                _ => intent.DestinationEntityId is null && intent.PageDelta is null
            };
            if (!validArguments)
                throw new ArgumentException($"Pending intent '{intent.Id}' has arguments incompatible with its action effect.", parameter);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(intent.DecisionReason))
                throw new ArgumentException($"Decided intent '{intent.Id}' must retain its decision reason.", parameter);
            if (intent.Status == IntentStatus.Committed)
            {
                if (string.IsNullOrWhiteSpace(intent.AdjudicatorId) ||
                    !session._actors.ContainsKey(intent.ActorId) ||
                    !session._entities.TryGetValue(intent.EntityId, out var entity) ||
                    !session._actions.ContainsKey(intent.ActionId) ||
                    !entity.AvailableActionIds.Contains(intent.ActionId))
                    throw new ArgumentException($"Committed intent '{intent.Id}' must retain its actor, entity, action, and adjudicator references.", parameter);
            }
        }
    }

    /// <summary>Creates an observer-scoped projection; non-player-visible entities are omitted.</summary>
    public SceneProjection Observe(string actorId)
    {
        if (!_actors.TryGetValue(actorId, out var actor)) throw new KeyNotFoundException($"Unknown actor '{actorId}'.");
        var visibleEntities = _entities.Values.Where(x => x.IsPlayerVisible).ToArray();
        var visibleIds = visibleEntities.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        var visible = visibleEntities.Select(entity =>
        {
            var permitted = entity.AvailableActionIds
                .Where(id => _actions.TryGetValue(id, out var action) &&
                    (action.RequiredCapability.Length == 0 || actor.Capabilities.Contains(action.RequiredCapability)))
                .Order(StringComparer.Ordinal).ToArray();

            // Never reveal a hidden container/location through a visible entity's parent link.
            var visibleParentId = visibleIds.Contains(entity.ParentId) ? entity.ParentId : null;
            return new ObservedEntity(entity.Id, entity.Name, visibleParentId, permitted, entity.IsOpen, entity.CurrentPage, entity.PageCount);
        }).ToArray();
        return new SceneProjection(Revision, actorId, visible);
    }

    /// <summary>Records a proposal only. No world state changes until adjudication.</summary>
    public IntentResult Propose(Guid intentId, string actorId, string entityId, string actionId,
        long expectedRevision, string? destinationEntityId = null, int? pageDelta = null)
    {
        if (intentId == Guid.Empty) throw new ArgumentException("Intent identity must be non-empty.", nameof(intentId));
        if (_intents.ContainsKey(intentId)) throw new InvalidOperationException($"Intent '{intentId}' already exists.");
        if (expectedRevision != Revision)
            return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Stale, "Scene revision changed.");
        if (!_actors.TryGetValue(actorId, out var actor))
            return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Unknown actor.");
        if (!_entities.TryGetValue(entityId, out var entity) || !entity.IsPlayerVisible)
            return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Entity is unavailable to this participant.");
        if (!_actions.TryGetValue(actionId, out var action) || !entity.AvailableActionIds.Contains(actionId))
            return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Action is not available for this entity.");
        if (action.RequiredCapability.Length > 0 && !actor.Capabilities.Contains(action.RequiredCapability))
            return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Actor lacks the required capability.");
        switch (action.Effect)
        {
            case SceneActionEffect.TakeIntoInventory:
                if (destinationEntityId != actor.InventoryContainerId || entity.ParentId == actor.InventoryContainerId || pageDelta is not null)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Taking must move an available object into the actor's own inventory.");
                break;
            case SceneActionEffect.PlaceAtDestination:
                if (entity.ParentId != actor.InventoryContainerId || string.IsNullOrWhiteSpace(destinationEntityId) ||
                    !_entities.TryGetValue(destinationEntityId, out var surface) || !surface.IsPlayerVisible ||
                    destinationEntityId == actor.InventoryContainerId || pageDelta is not null)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Placing requires an object held in the actor's inventory and a visible destination surface.");
                break;
            case SceneActionEffect.OpenBook:
                if (entity.PageCount == 0 || entity.IsOpen || destinationEntityId is not null || pageDelta is not null)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Only a closed, page-bearing book can be opened.");
                break;
            case SceneActionEffect.CloseBook:
                if (entity.PageCount == 0 || !entity.IsOpen || destinationEntityId is not null || pageDelta is not null)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Only an open, page-bearing book can be closed.");
                break;
            case SceneActionEffect.TurnBookSpread:
                if (entity.PageCount == 0 || !entity.IsOpen || destinationEntityId is not null ||
                    pageDelta is not (2 or -2) || entity.CurrentPage + pageDelta < 0 ||
                    entity.CurrentPage + pageDelta > entity.PageCount - 2)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Turning pages requires an open book and a valid adjacent two-page spread.");
                break;
            case SceneActionEffect.None:
                if (destinationEntityId is not null || pageDelta is not null)
                    return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "This action does not accept a destination or page movement.");
                break;
            default:
                return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision, IntentStatus.Rejected, "Action effect is not supported.");
        }
        return Record(intentId, actorId, entityId, actionId, destinationEntityId, expectedRevision,
            IntentStatus.PendingAdjudication, action.RequiresReferee ? null : "Automatic resolution is not enabled in this proof.", pageDelta);
    }

    /// <summary>Adjudicates against the exact revision on which the proposal was made.</summary>
    public IntentResult Adjudicate(Guid intentId, bool accepted, string adjudicatorId, string reason)
    {
        if (string.IsNullOrWhiteSpace(adjudicatorId)) throw new ArgumentException("Adjudicator identity is required.", nameof(adjudicatorId));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A decision reason is required.", nameof(reason));
        if (!_intents.TryGetValue(intentId, out var intent)) throw new KeyNotFoundException($"Unknown intent '{intentId}'.");
        if (intent.Status != IntentStatus.PendingAdjudication) throw new InvalidOperationException("Only pending intents may be adjudicated.");
        if (intent.ExpectedRevision != Revision)
            return Replace(intent with { Status = IntentStatus.Stale, DecisionReason = "Scene revision changed before adjudication.", AdjudicatorId = adjudicatorId });
        if (!accepted) return Replace(intent with { Status = IntentStatus.Rejected, DecisionReason = reason, AdjudicatorId = adjudicatorId });
        var target = _entities[intent.EntityId];
        var action = _actions[intent.ActionId];
        switch (action.Effect)
        {
            case SceneActionEffect.TakeIntoInventory:
            case SceneActionEffect.PlaceAtDestination:
                var destinationId = intent.DestinationEntityId!;
                if (WouldCreateParentCycle(target.Id, destinationId))
                    return Replace(intent with { Status = IntentStatus.Rejected, DecisionReason = "The destination is inside the entity being moved or has an invalid parent chain.", AdjudicatorId = adjudicatorId });
                _entities[target.Id] = target with { ParentId = destinationId };
                break;
            case SceneActionEffect.OpenBook:
                _entities[target.Id] = target with { IsOpen = true };
                break;
            case SceneActionEffect.CloseBook:
                _entities[target.Id] = target with { IsOpen = false };
                break;
            case SceneActionEffect.TurnBookSpread:
                _entities[target.Id] = target with { CurrentPage = target.CurrentPage + intent.PageDelta!.Value };
                break;
            case SceneActionEffect.None:
                break;
            default:
                return Replace(intent with { Status = IntentStatus.Rejected, DecisionReason = "Action effect is not supported.", AdjudicatorId = adjudicatorId });
        }
        Revision++;
        return Replace(intent with { Status = IntentStatus.Committed, DecisionReason = reason, AdjudicatorId = adjudicatorId });
    }


    /// <summary>Rejects cyclic parent relationships while allowing self-parented world roots.</summary>
    private void ValidateParentGraph()
    {
        foreach (var entity in _entities.Values)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var currentId = entity.Id;
            while (true)
            {
                if (!visited.Add(currentId))
                    throw new ArgumentException($"Scene hierarchy contains a parent cycle involving '{currentId}'.");

                var current = _entities[currentId];
                if (current.ParentId == current.Id)
                    break;

                currentId = current.ParentId;
            }
        }
    }

    private bool WouldCreateParentCycle(string entityId, string destinationId)
    {
        var currentId = destinationId;
        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (visited.Add(currentId))
        {
            if (currentId == entityId) return true;
            if (!_entities.TryGetValue(currentId, out var current)) return true;
            if (current.ParentId == currentId) return false;
            currentId = current.ParentId;
        }

        // Existing cycles or malformed chains fail closed rather than compounding corruption.
        return true;
    }

    private IntentResult Record(Guid id, string actor, string entity, string action, string? destination,
        long expected, IntentStatus status, string? reason, int? pageDelta = null)
    {
        var intent = new SceneIntent(id, actor, entity, action, destination, expected, status, reason, null, pageDelta);
        _intents.Add(id, intent);
        return new IntentResult(intent, Revision);
    }

    private IntentResult Replace(SceneIntent intent)
    {
        _intents[intent.Id] = intent;
        return new IntentResult(intent, Revision);
    }

    private static IReadOnlySet<string> CopySet(IReadOnlySet<string> values, string parameter)
    {
        ArgumentNullException.ThrowIfNull(values, parameter);
        var copy = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Set values must be non-empty.", parameter);
            copy.Add(value);
        }
        return copy;
    }

    private static void RequireText(string value, string label, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{label} must be non-empty.", parameter);
    }

    private static Dictionary<string, T> UniqueById<T>(IEnumerable<T> items, Func<T, string> id, string parameter)
    {
        ArgumentNullException.ThrowIfNull(items);
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is null) throw new ArgumentException("Collection entries must be non-null.", parameter);
            var key = id(item);
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("IDs must be non-empty.", parameter);
            if (!result.TryAdd(key, item)) throw new ArgumentException($"Duplicate ID '{key}'.", parameter);
        }
        return result;
    }
}