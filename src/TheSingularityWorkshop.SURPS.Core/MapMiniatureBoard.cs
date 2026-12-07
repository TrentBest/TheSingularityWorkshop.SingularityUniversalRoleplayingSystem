namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>A reusable miniature type offered by a tabletop selection bin.</summary>
public sealed record MiniatureType(string Id, string Name, string Category);

/// <summary>A deliberate selection from a miniature bin; selection alone does not create an instance.</summary>
public sealed record MiniatureSelection(string MiniatureTypeId);

/// <summary>A placed or placeable miniature instance with stable identity.</summary>
public sealed record MiniatureInstance(string Id, string MiniatureTypeId);

/// <summary>Coordinates are expressed in the referenced map's own coordinate space.</summary>
public sealed record MiniatureMapPlacement(
    string InstanceId,
    string MapId,
    double X,
    double Y,
    double RotationDegrees = 0,
    int Layer = 0);

/// <summary>
/// Validated catalogue of miniature types. Categories are the bins shown to a tabletop participant.
/// </summary>
public sealed class MiniatureCatalog
{
    private readonly IReadOnlyDictionary<string, MiniatureType> _types;

    public MiniatureCatalog(IEnumerable<MiniatureType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        var index = new Dictionary<string, MiniatureType>(StringComparer.Ordinal);
        foreach (var type in types)
        {
            ArgumentNullException.ThrowIfNull(type);
            RequireText(type.Id, nameof(types));
            RequireText(type.Name, nameof(types));
            RequireText(type.Category, nameof(types));
            if (!index.TryAdd(type.Id, type))
                throw new ArgumentException($"Duplicate miniature type ID '{type.Id}'.", nameof(types));
        }
        _types = index;
    }

    public IReadOnlyList<string> Categories => _types.Values.Select(x => x.Category)
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    public IReadOnlyList<MiniatureType> GetBin(string category)
    {
        RequireText(category, nameof(category));
        return _types.Values.Where(x => x.Category == category)
            .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
    }

    public MiniatureSelection Select(string miniatureTypeId)
    {
        if (!_types.ContainsKey(miniatureTypeId))
            throw new KeyNotFoundException($"Unknown miniature type '{miniatureTypeId}'.");
        return new MiniatureSelection(miniatureTypeId);
    }

    public MiniatureType GetType(string miniatureTypeId) =>
        _types.TryGetValue(miniatureTypeId, out var type) ? type :
            throw new KeyNotFoundException($"Unknown miniature type '{miniatureTypeId}'.");

    private static void RequireText(string value, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Miniature identifiers and labels must be non-empty.", parameter);
    }
}

/// <summary>
/// Places stable miniature instances on independently identified SURPS maps. It deliberately
/// stores map-local coordinates and never rewrites map features or nested-map parent placements.
/// </summary>
public sealed class MapMiniatureBoard
{
    private readonly HostedMapGraph _maps;
    private readonly MiniatureCatalog _catalog;
    private readonly Dictionary<string, MiniatureInstance> _instances = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MiniatureMapPlacement> _placements = new(StringComparer.Ordinal);

    public MapMiniatureBoard(HostedMapGraph maps, MiniatureCatalog catalog)
    {
        _maps = maps ?? throw new ArgumentNullException(nameof(maps));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public IReadOnlyCollection<MiniatureInstance> Instances => _instances.Values.ToArray();

    public MiniatureInstance Instantiate(string instanceId, MiniatureSelection selection)
    {
        if (string.IsNullOrWhiteSpace(instanceId)) throw new ArgumentException("Instance identity is required.", nameof(instanceId));
        ArgumentNullException.ThrowIfNull(selection);
        _ = _catalog.GetType(selection.MiniatureTypeId);
        var instance = new MiniatureInstance(instanceId, selection.MiniatureTypeId);
        if (!_instances.TryAdd(instanceId, instance))
            throw new ArgumentException($"Duplicate miniature instance ID '{instanceId}'.", nameof(instanceId));
        return instance;
    }

    public MiniatureMapPlacement Place(string instanceId, string mapId, double x, double y,
        double rotationDegrees = 0, int layer = 0)
    {
        if (!_instances.ContainsKey(instanceId))
            throw new KeyNotFoundException($"Unknown miniature instance '{instanceId}'.");
        _ = _maps.GetMap(mapId);
        ValidateCoordinates(x, y, rotationDegrees);
        var placement = new MiniatureMapPlacement(instanceId, mapId, x, y, rotationDegrees, layer);
        if (!_placements.TryAdd(instanceId, placement))
            throw new InvalidOperationException($"Miniature '{instanceId}' is already placed; use Move to reposition it.");
        return placement;
    }

    public MiniatureMapPlacement Move(string instanceId, string mapId, double x, double y,
        double rotationDegrees = 0, int layer = 0)
    {
        if (!_placements.ContainsKey(instanceId))
            throw new KeyNotFoundException($"Miniature '{instanceId}' has not been placed.");
        _ = _maps.GetMap(mapId);
        ValidateCoordinates(x, y, rotationDegrees);
        var placement = new MiniatureMapPlacement(instanceId, mapId, x, y, rotationDegrees, layer);
        _placements[instanceId] = placement;
        return placement;
    }

    public bool Remove(string instanceId) => _placements.Remove(instanceId);

    public IReadOnlyList<MiniatureMapPlacement> GetPlacements(string mapId)
    {
        _ = _maps.GetMap(mapId);
        return _placements.Values.Where(x => x.MapId == mapId)
            .OrderBy(x => x.Layer).ThenBy(x => x.InstanceId, StringComparer.Ordinal).ToArray();
    }

    private static void ValidateCoordinates(double x, double y, double rotationDegrees)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(rotationDegrees))
            throw new ArgumentException("Miniature coordinates and rotation must be finite.");
    }
}
