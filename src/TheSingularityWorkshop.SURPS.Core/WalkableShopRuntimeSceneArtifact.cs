using System.Security.Cryptography;
using System.Text.Json;

namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>
/// Runtime-safe join between the authoritative semantic session projection and the
/// deterministic, catalogue-pinned walkable-shop layout. It contains no renderer policy,
/// observer pose, collision state, or Visualize resource implementation.
/// </summary>
public sealed class WalkableShopRuntimeSceneArtifact
{
    private WalkableShopRuntimeSceneArtifact(
        Guid sessionId, long sessionRevision, string observerId,
        string sourceRevision, string catalogueSha256, string coordinateFrame,
        string units, string placementPolicy, IReadOnlyList<WalkableShopDisplayInstance> instances)
    {
        SessionId = sessionId;
        SessionRevision = sessionRevision;
        ObserverId = observerId;
        SourceRevision = sourceRevision;
        CatalogueSha256 = catalogueSha256;
        CoordinateFrame = coordinateFrame;
        Units = units;
        PlacementPolicy = placementPolicy;
        Instances = Array.AsReadOnly(instances.ToArray());
    }

    public Guid SessionId { get; }
    public long SessionRevision { get; }
    public string ObserverId { get; }
    public string SourceRevision { get; }
    public string CatalogueSha256 { get; }
    public string CoordinateFrame { get; }
    public string Units { get; }
    public string PlacementPolicy { get; }
    public IReadOnlyList<WalkableShopDisplayInstance> Instances { get; }

    /// <summary>
    /// Joins one exact session revision and participant projection to a generated layout.
    /// The caller supplies the source revision expected by its build/runtime boundary.
    /// </summary>
    public static WalkableShopRuntimeSceneArtifact Create(
        SceneSession session, string observerId,
        ReadOnlyMemory<byte> catalogueBytes, ReadOnlyMemory<byte> layoutBytes,
        string expectedSourceRevision)
    {
        ArgumentNullException.ThrowIfNull(session);
        RequireText(observerId, nameof(observerId));
        RequireText(expectedSourceRevision, nameof(expectedSourceRevision));
        if (catalogueBytes.IsEmpty) throw new ArgumentException("Canonical catalogue bytes are required.", nameof(catalogueBytes));
        if (layoutBytes.IsEmpty) throw new ArgumentException("Generated layout bytes are required.", nameof(layoutBytes));

        using var catalogueDocument = JsonDocument.Parse(catalogueBytes);
        using var layoutDocument = JsonDocument.Parse(layoutBytes);
        var catalogue = catalogueDocument.RootElement;
        var layout = layoutDocument.RootElement;
        if (catalogue.GetProperty("schemaVersion").GetInt32() != 1 ||
            !catalogue.TryGetProperty("books", out var books) || books.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Unsupported canonical SURPS catalogue schema.");

        if (RequiredString(layout, "schema") != "surps.walkable-shop-layout.v1")
            throw new InvalidOperationException("Unsupported walkable shop layout schema.");
        var sourceRevision = RequiredString(layout, "sourceRevision");
        if (!string.Equals(sourceRevision, expectedSourceRevision, StringComparison.Ordinal))
            throw new InvalidOperationException("Walkable shop layout was generated from a different SURPS source revision.");

        var digest = Convert.ToHexStringLower(SHA256.HashData(catalogueBytes.Span));
        if (!string.Equals(RequiredString(layout, "catalogueSha256"), digest, StringComparison.Ordinal))
            throw new InvalidOperationException("Walkable shop layout does not pin the exact canonical catalogue bytes.");

        var bookIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var book in books.EnumerateArray())
            if (!bookIds.Add(RequiredString(book, "id")))
                throw new InvalidOperationException("Canonical catalogue contains duplicate book identities.");
        if (bookIds.Count == 0)
            throw new InvalidOperationException("Canonical catalogue contains no books.");

        var coordinateFrame = RequiredString(layout, "coordinateFrame");
        var units = RequiredString(layout, "units");
        var placementPolicy = RequiredString(layout, "placementPolicy");
        if (!layout.TryGetProperty("instances", out var instanceArray) || instanceArray.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Walkable shop layout has no display-instance array.");

        var projection = session.Observe(observerId);
        var sessionSnapshot = session.CaptureSnapshot();
        if (projection.Revision != sessionSnapshot.Revision)
            throw new InvalidOperationException("SURPS session changed while the participant projection was being captured.");
        var observed = projection.Entities.ToDictionary(entity => entity.Id, StringComparer.Ordinal);
        var instances = new List<WalkableShopDisplayInstance>();
        var sceneIds = new HashSet<string>(StringComparer.Ordinal);
        var mappedBooks = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in instanceArray.EnumerateArray())
        {
            var sceneEntityId = RequiredString(item, "sceneEntityId");
            var bookId = RequiredString(item, "bookId");
            if (!sceneIds.Add(sceneEntityId) || !mappedBooks.Add(bookId))
                throw new InvalidOperationException("Walkable layout contains duplicate scene or book identities.");
            if (!bookIds.Contains(bookId))
                throw new InvalidOperationException($"Walkable display '{sceneEntityId}' references unknown catalogue book '{bookId}'.");
            if (!observed.TryGetValue(sceneEntityId, out var entity) ||
                !entity.AvailableActions.Contains("inspect", StringComparer.Ordinal) ||
                !entity.AvailableActions.Contains("take", StringComparer.Ordinal))
                throw new InvalidOperationException($"SURPS participant projection does not authorize the expected inspect/take affordances for '{sceneEntityId}'.");

            var position = ReadVector(item.GetProperty("position"), "position");
            var boundsElement = item.GetProperty("bounds");
            var bounds = new WalkableShopBounds(
                ReadFinite(boundsElement, "minX"), ReadFinite(boundsElement, "maxX"),
                ReadFinite(boundsElement, "minY"), ReadFinite(boundsElement, "maxY"),
                ReadFinite(boundsElement, "minZ"), ReadFinite(boundsElement, "maxZ"));
            if (bounds.MinX > bounds.MaxX || bounds.MinY > bounds.MaxY || bounds.MinZ > bounds.MaxZ ||
                position.X < bounds.MinX || position.X > bounds.MaxX ||
                position.Y < bounds.MinY || position.Y > bounds.MaxY ||
                position.Z < bounds.MinZ || position.Z > bounds.MaxZ)
                throw new InvalidOperationException($"Walkable display '{sceneEntityId}' has invalid spatial bounds.");

            var affordances = item.GetProperty("affordances").EnumerateArray()
                .Select(value => value.GetString() ?? throw new InvalidOperationException("Layout affordance cannot be null."))
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            if (!affordances.Contains("inspect", StringComparer.Ordinal) ||
                !affordances.Contains("take", StringComparer.Ordinal))
                throw new InvalidOperationException($"Walkable display '{sceneEntityId}' is missing required affordances.");
            if (affordances.Any(affordance => !entity.AvailableActions.Contains(affordance, StringComparer.Ordinal)))
                throw new InvalidOperationException($"Walkable display '{sceneEntityId}' declares an affordance not authorized by the SURPS participant projection.");

            var facing = RequiredString(item, "facing");
            var wallSide = RequiredString(item, "wallSide");
            var coverAssetPath = item.TryGetProperty("coverAssetPath", out var cover) && cover.ValueKind != JsonValueKind.Null
                ? cover.GetString() : null;
            instances.Add(new WalkableShopDisplayInstance(
                sceneEntityId, bookId, wallSide, facing, position, bounds, Array.AsReadOnly(affordances), coverAssetPath));
        }

        if (mappedBooks.Count != bookIds.Count || !mappedBooks.SetEquals(bookIds))
            throw new InvalidOperationException("Walkable layout does not map every canonical catalogue book exactly once.");

        return new WalkableShopRuntimeSceneArtifact(
            sessionSnapshot.SessionId, sessionSnapshot.Revision, projection.ObserverId,
            sourceRevision, digest, coordinateFrame, units, placementPolicy, instances);
    }

    /// <summary>Returns false when the session revision, participant, or catalogue bytes have changed.</summary>
    public bool IsCurrent(SceneSession session, string observerId, ReadOnlyMemory<byte> catalogueBytes)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!string.Equals(observerId, ObserverId, StringComparison.Ordinal) || catalogueBytes.IsEmpty)
            return false;
        var snapshot = session.CaptureSnapshot();
        if (snapshot.SessionId != SessionId || snapshot.Revision != SessionRevision)
            return false;
        SceneProjection projection;
        try { projection = session.Observe(observerId); }
        catch (KeyNotFoundException) { return false; }
        if (projection.Revision != SessionRevision || !string.Equals(projection.ObserverId, ObserverId, StringComparison.Ordinal))
            return false;
        var digest = Convert.ToHexStringLower(SHA256.HashData(catalogueBytes.Span));
        return string.Equals(digest, CatalogueSha256, StringComparison.Ordinal);
    }

    private static WalkableShopVector3 ReadVector(JsonElement element, string name) =>
        new(ReadFinite(element, "x"), ReadFinite(element, "y"), ReadFinite(element, "z"));

    private static float ReadFinite(JsonElement element, string name)
    {
        var value = element.GetProperty(name).GetSingle();
        if (!float.IsFinite(value)) throw new InvalidOperationException($"Layout coordinate '{name}' must be finite.");
        return value;
    }

    private static string RequiredString(JsonElement element, string name)
    {
        var value = element.GetProperty(name).GetString();
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException($"Layout/catalogue field '{name}' is required.");
        return value;
    }

    private static void RequireText(string value, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("A non-empty value is required.", parameter);
    }
}

public sealed record WalkableShopVector3(float X, float Y, float Z);
public sealed record WalkableShopBounds(float MinX, float MaxX, float MinY, float MaxY, float MinZ, float MaxZ);
public sealed record WalkableShopDisplayInstance(
    string SceneEntityId, string BookId, string WallSide, string Facing,
    WalkableShopVector3 Position, WalkableShopBounds Bounds,
    IReadOnlyList<string> Affordances, string? CoverAssetPath);
