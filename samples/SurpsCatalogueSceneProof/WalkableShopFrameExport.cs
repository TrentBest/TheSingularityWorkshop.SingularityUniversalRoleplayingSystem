using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.SURPS.Core;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

internal static class WalkableShopFrameExport
{
    private const string SourceId = "surps.shop.walkable";
    private const string ObserverId = "surps.shop.visitor";

    public static async Task GenerateAsync(string root)
    {
        var catalogueBytes = await File.ReadAllBytesAsync(Path.Combine(root, "docs", "assets", "game-store-catalog.json"));
        var layoutPath = Path.Combine(root, "docs", "assets", "generated", "surps-walkable-shop-layout.json");
        using var layoutDocument = JsonDocument.Parse(await File.ReadAllTextAsync(layoutPath));
        using var catalogueDocument = JsonDocument.Parse(catalogueBytes);
        var layout = layoutDocument.RootElement;
        var catalogue = catalogueDocument.RootElement;
        if (layout.GetProperty("schema").GetString() != "surps.walkable-shop-layout.v1")
            throw new InvalidOperationException("Unsupported walkable shop layout schema.");
        var digest = Convert.ToHexStringLower(SHA256.HashData(catalogueBytes));
        if (layout.GetProperty("catalogueSha256").GetString() != digest)
            throw new InvalidOperationException("Walkable shop layout does not pin the exact canonical catalogue bytes.");

        var categories = catalogue.GetProperty("books").EnumerateArray()
            .ToDictionary(book => Required(book, "id"), book => Required(book, "category"), StringComparer.Ordinal);
        var instances = layout.GetProperty("instances").EnumerateArray().Select(item => new LayoutInstance(
            Required(item, "sceneEntityId"),
            Required(item, "bookId"),
            item.GetProperty("position").GetProperty("x").GetSingle(),
            item.GetProperty("position").GetProperty("y").GetSingle(),
            item.GetProperty("position").GetProperty("z").GetSingle())).ToArray();
        if (instances.Length != categories.Count * 2 ||
            instances.Select(item => item.SceneEntityId).Distinct(StringComparer.Ordinal).Count() != instances.Length ||
            instances.Any(item => !categories.ContainsKey(item.BookId)))
            throw new InvalidOperationException("The walkable layout has incomplete or duplicate sourcebook display identities.");

        var entities = new List<SceneEntity>
        {
            new("world", "SURPS world", "world", new HashSet<string>(), false),
            new("shop-floor", "SURPS sourcebook shop", "world", new HashSet<string>()),
            new("visitor-inventory", "Visitor inventory", "shop-floor", new HashSet<string>(), false)
        };
        entities.AddRange(instances.Select(item => new SceneEntity(
            item.SceneEntityId, categories[item.BookId] + " sourcebook display", "shop-floor",
            new HashSet<string>(["inspect", "take"], StringComparer.Ordinal))));
        var session = new SceneSession(
            entities,
            [new SceneActor("visitor", "visitor-inventory", new HashSet<string>(["shop.take"], StringComparer.Ordinal))],
            [
                new SceneAction("inspect", string.Empty, false),
                new SceneAction("take", "shop.take", false, SceneActionEffect.TakeIntoInventory)
            ]);
        var projection = session.Observe("visitor");
        var observed = projection.Entities.ToDictionary(item => item.Id, StringComparer.Ordinal);
        if (instances.Any(item => !observed.TryGetValue(item.SceneEntityId, out var visible) ||
            !visible.AvailableActions.Contains("inspect", StringComparer.Ordinal) ||
            !visible.AvailableActions.Contains("take", StringComparer.Ordinal)))
            throw new InvalidOperationException("The authoritative SURPS projection lost a visible display identity or affordance.");

        var observerPosition = new Vector3(0, 1.7f, 6.2f);
        var observerTarget = new Vector3(0, 1.3f, 0);
        var view = new RenderView(
            observerPosition,
            Matrix4x4.CreateLookAt(observerPosition, observerTarget, Vector3.UnitY),
            Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 16f / 9f, 0.08f, 180f));

        var interactive = new EventHorizon("Interactive", 2.5, 30);
        var near = new EventHorizon("Near", 14, 10);
        var distant = new EventHorizon("Distant", 60, 2);
        var semantic = new EventHorizon("Semantic", 500, 0.25);
        var policy = new ObserverRepresentationPolicy(
        [
            new RepresentationHorizonRule(interactive, RepresentationTarget.Interactive),
            new RepresentationHorizonRule(near, RepresentationTarget.Near),
            new RepresentationHorizonRule(distant, RepresentationTarget.Distant),
            new RepresentationHorizonRule(semantic, RepresentationTarget.Semantic)
        ]);

        var geometryId = new RenderResourceId(StableId("geometry:surps.book-display.cuboid.v1"));
        var geometry = new VisualizerGeometry(1,
        [
            Vertex(-.5f,-.5f,-.5f), Vertex(.5f,-.5f,-.5f),
            Vertex(.5f,.5f,-.5f), Vertex(-.5f,.5f,-.5f),
            Vertex(-.5f,-.5f,.5f), Vertex(.5f,-.5f,.5f),
            Vertex(.5f,.5f,.5f), Vertex(-.5f,.5f,.5f)
        ],
        [
            4,5,6, 4,6,7, 1,0,3, 1,3,2,
            0,4,7, 0,7,3, 5,1,2, 5,2,6,
            3,7,6, 3,6,2, 0,1,5, 0,5,4
        ]);
        var resourceCatalog = new VisualizerResourceCatalog();
        resourceCatalog.SetGeometry(new VisualizerResourceId(geometryId.Value), geometry);
        var renderResources = new List<RenderSceneResource>
        {
            new(geometryId, RenderSceneResourceKind.Geometry, projection.Revision)
        };
        var materialIds = new Dictionary<string, RenderResourceId>(StringComparer.Ordinal);
        var colors = new Dictionary<string, Vector4>(StringComparer.Ordinal);
        var renderEntities = new List<RenderSceneEntity>(instances.Length);
        foreach (var category in categories.Values.Distinct(StringComparer.Ordinal))
        {
            var id = new RenderResourceId(StableId("material:surps.shop.category:" + category));
            if (!materialIds.TryAdd(category, id))
                throw new InvalidOperationException("Duplicate SURPS category material identity.");
            var color = CategoryColor(category);
            colors.Add(category, color);
            resourceCatalog.SetMaterial(new VisualizerResourceId(id.Value), new VisualizerMaterial(1, color));
            renderResources.Add(new RenderSceneResource(id, RenderSceneResourceKind.Material, projection.Revision));
        }

        foreach (var instance in instances)
        {
            var distance = Vector3.Distance(observerPosition, new Vector3(instance.X, instance.Y, instance.Z));
            var decision = policy.Select(distance, RepresentationTarget.Semantic);
            var representation = Enum.Parse<RendererRepresentation>(decision.Representation.ToString(), ignoreCase: false);
            var entityId = new RenderEntityId(StableId("entity:" + instance.SceneEntityId));
            var transform = Matrix4x4.CreateScale(.30f, .66f, .28f) *
                Matrix4x4.CreateTranslation(instance.X, instance.Y, instance.Z);
            renderEntities.Add(new RenderSceneEntity(
                entityId,
                "surps.book-display." + categories[instance.BookId].ToLowerInvariant(),
                transform,
                geometryId,
                materialIds[categories[instance.BookId]],
                geometry.Indices.Count,
                0,
                0,
                representation));
        }

        var sourceRevisionToken = $"surps:{RequiredEnvironment("SURPS_SOURCE_REVISION")}:catalogue-sha256:{digest}";
        var snapshot = new RenderSceneSnapshot(
            SourceId,
            projection.Revision,
            "surps.shop-floor",
            "metres",
            renderEntities,
            renderResources,
            sourceRevisionToken);
        var frame = snapshot.CreateFrame(view, ObserverId, observerRevision: 1);
        var adapter = new RendererFrameAdapter();
        var adapted = adapter.AdaptWithProvenance(frame);
        if (!adapted.HasSourceProvenance || !adapted.HasObserverProvenance ||
            adapted.SourceId != SourceId || adapted.ObserverId != ObserverId ||
            adapted.SourceRevision != projection.Revision ||
            adapted.ObserverRevision != 1 ||
            adapted.Frame.Commands.Count != instances.Length ||
            adapted.Frame.Commands.Select(command => command.Entity.Value).Distinct().Count() != instances.Length)
            throw new InvalidOperationException("Renderer → Visualize adapter lost shop entity identity or source/observer provenance.");

        var provenance = new VisualizerFrameProvenance(
            adapted.SourceId,
            adapted.SourceRevision,
            adapted.SourceRevisionId,
            adapted.ObserverId,
            adapted.ObserverRevision);
        var json = VisualizerFrameSubmissionExporter.Export(adapted.Frame, resourceCatalog, provenance);
        var output = Path.Combine(root, "docs", "assets", "generated", "surps-walkable-shop-frame.json");
        await File.WriteAllTextAsync(output, json, new UTF8Encoding(false));
        Console.WriteLine($"Renderer → Visualize browser frame: {output}");
        Console.WriteLine($"Source={adapted.SourceId}@{adapted.SourceRevision}; observer={adapted.ObserverId}@{adapted.ObserverRevision}; commands={adapted.Frame.Commands.Count}; categories={materialIds.Count}");
    }

    private static string Required(JsonElement value, string property) =>
        value.TryGetProperty(property, out var item) && item.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(item.GetString())
            ? item.GetString()!
            : throw new InvalidOperationException($"Required shop projection field '{property}' is missing.");

    private static string RequiredEnvironment(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Missing exact source revision environment value '{name}'.");

    private static VisualizerVertex Vertex(float x, float y, float z) =>
        new(new Vector3(x, y, z), Vector3.UnitZ, Vector2.Zero, Vector4.One);

    private static ulong StableId(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        var id = BitConverter.ToUInt64(hash, 0) & 0x001f_ffff_ffff_ffffUL;
        return id == 0 ? 1UL : id;
    }

    private static Vector4 CategoryColor(string category)
    {
        var colors = new[]
        {
            new Vector4(.24f,.72f,.91f,1), new Vector4(.35f,.78f,.58f,1),
            new Vector4(.91f,.65f,.31f,1), new Vector4(.68f,.54f,.91f,1),
            new Vector4(.87f,.48f,.49f,1), new Vector4(.49f,.68f,.83f,1)
        };
        return colors[(int)(StableId("category:" + category) % (ulong)colors.Length)];
    }

    private sealed record LayoutInstance(string SceneEntityId, string BookId, float X, float Y, float Z);
}
