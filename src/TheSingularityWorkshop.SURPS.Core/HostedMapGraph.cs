namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>
/// A map's detailed, SURPS-owned content. Presentation inside another map is deliberately
/// stored separately so a parent can show a compact portal without flattening child detail.
/// </summary>
public sealed record SurpsMapFeature(string Id, string Kind, string Data);

public sealed record SurpsMapDefinition(
    string Id,
    string Name,
    string CoordinateSpace,
    IReadOnlyList<SurpsMapFeature> Features);

/// <summary>How a hosted map is represented on its parent's surface.</summary>
public sealed record MapSurfacePlacement(
    double X,
    double Y,
    double Width,
    double Height,
    double RotationDegrees = 0,
    int Layer = 0);

/// <summary>
/// A stable link from a parent map to a separately identified child map.
/// The placement describes only the child's appearance in the parent.
/// </summary>
public sealed record HostedMapLink(
    string Id,
    string ParentMapId,
    string ChildMapId,
    string DisplayLabel,
    MapSurfacePlacement Placement);

/// <summary>
/// Parent-facing projection of a nested map. It intentionally omits the child's detailed
/// features; callers resolve ChildMapId to inspect or enter the complete child experience.
/// </summary>
public sealed record HostedMapProjection(
    string LinkId,
    string ChildMapId,
    string ChildName,
    string DisplayLabel,
    MapSurfacePlacement Placement);

/// <summary>
/// Validated in-memory graph of SURPS maps and nested-map links. Map identity and detailed
/// features remain independent of each parent's presentation choice.
/// </summary>
public sealed class HostedMapGraph
{
    private readonly IReadOnlyDictionary<string, SurpsMapDefinition> _maps;
    private readonly IReadOnlyList<HostedMapLink> _links;

    public HostedMapGraph(IEnumerable<SurpsMapDefinition> maps, IEnumerable<HostedMapLink> links)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(links);

        var mapIndex = new Dictionary<string, SurpsMapDefinition>(StringComparer.Ordinal);
        foreach (var map in maps)
        {
            ArgumentNullException.ThrowIfNull(map);
            RequireText(map.Id, "Map IDs");
            RequireText(map.Name, "Map names");
            RequireText(map.CoordinateSpace, "Coordinate spaces");
            ArgumentNullException.ThrowIfNull(map.Features);
            var featureIds = new HashSet<string>(StringComparer.Ordinal);
            var features = map.Features.Select(feature =>
            {
                ArgumentNullException.ThrowIfNull(feature);
                RequireText(feature.Id, "Feature IDs");
                RequireText(feature.Kind, "Feature kinds");
                if (!featureIds.Add(feature.Id))
                    throw new ArgumentException($"Map '{map.Id}' contains duplicate feature ID '{feature.Id}'.", nameof(maps));
                return feature;
            }).ToArray();
            if (!mapIndex.TryAdd(map.Id, map with { Features = features }))
                throw new ArgumentException($"Duplicate map ID '{map.Id}'.", nameof(maps));
        }

        var linkList = links.ToArray();
        var linkIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var link in linkList)
        {
            ArgumentNullException.ThrowIfNull(link);
            RequireText(link.Id, "Hosted-map link IDs");
            RequireText(link.DisplayLabel, "Hosted-map display labels");
            if (!linkIds.Add(link.Id))
                throw new ArgumentException($"Duplicate hosted-map link ID '{link.Id}'.", nameof(links));
            if (!mapIndex.ContainsKey(link.ParentMapId) || !mapIndex.ContainsKey(link.ChildMapId))
                throw new ArgumentException($"Hosted-map link '{link.Id}' references an unknown parent or child map.", nameof(links));
            if (link.ParentMapId == link.ChildMapId)
                throw new ArgumentException($"Map '{link.ParentMapId}' cannot host itself.", nameof(links));
            ValidatePlacement(link.Placement, link.Id);
        }

        ValidateAcyclic(mapIndex.Keys, linkList);
        _maps = mapIndex;
        _links = linkList;
    }

    public IReadOnlyCollection<SurpsMapDefinition> Maps => _maps.Values.ToArray();

    public SurpsMapDefinition GetMap(string mapId) =>
        _maps.TryGetValue(mapId, out var map) ? map : throw new KeyNotFoundException($"Unknown map '{mapId}'.");

    /// <summary>Returns compact parent-surface representations, not flattened child-map content.</summary>
    public IReadOnlyList<HostedMapProjection> GetHostedMaps(string parentMapId)
    {
        _ = GetMap(parentMapId);
        return _links.Where(link => link.ParentMapId == parentMapId)
            .Select(link =>
            {
                var child = _maps[link.ChildMapId];
                return new HostedMapProjection(link.Id, child.Id, child.Name, link.DisplayLabel, link.Placement);
            }).ToArray();
    }

    private static void ValidatePlacement(MapSurfacePlacement placement, string linkId)
    {
        ArgumentNullException.ThrowIfNull(placement);
        if (!double.IsFinite(placement.X) || !double.IsFinite(placement.Y) ||
            !double.IsFinite(placement.Width) || !double.IsFinite(placement.Height) ||
            !double.IsFinite(placement.RotationDegrees) || placement.Width <= 0 || placement.Height <= 0)
            throw new ArgumentException($"Hosted-map link '{linkId}' has an invalid parent-surface placement.");
    }

    private static void ValidateAcyclic(IEnumerable<string> mapIds, IReadOnlyList<HostedMapLink> links)
    {
        var childrenByParent = links.GroupBy(link => link.ParentMapId)
            .ToDictionary(group => group.Key, group => group.Select(link => link.ChildMapId).ToArray(), StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);

        void Visit(string mapId)
        {
            if (visited.Contains(mapId)) return;
            if (!visiting.Add(mapId))
                throw new ArgumentException($"Nested map graph contains a cycle involving '{mapId}'.");
            if (childrenByParent.TryGetValue(mapId, out var children))
                foreach (var childId in children) Visit(childId);
            visiting.Remove(mapId);
            visited.Add(mapId);
        }

        foreach (var mapId in mapIds) Visit(mapId);
    }

    private static void RequireText(string value, string label)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException($"{label} must be non-empty.");
    }
}
