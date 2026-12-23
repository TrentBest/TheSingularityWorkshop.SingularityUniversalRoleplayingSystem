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
            Required(item, "facing"),
            item.GetProperty("position").GetProperty("x").GetSingle(),
            item.GetProperty("position").GetProperty("y").GetSingle(),
            item.GetProperty("position").GetProperty("z").GetSingle())).ToArray();
        if (instances.Length != categories.Count ||
            instances.Select(item => item.SceneEntityId).Distinct(StringComparer.Ordinal).Count() != instances.Length ||
            instances.Any(item => !categories.ContainsKey(item.BookId)))
            throw new InvalidOperationException("The walkable layout has incomplete or duplicate sourcebook display identities.");

        var environment = BuildEnvironment();
        var entities = new List<SceneEntity>
        {
            new("world", "SURPS world", "world", new HashSet<string>(), false),
            new("shop-floor", "SURPS sourcebook shop", "world", new HashSet<string>()),
            new("visitor-inventory", "Visitor inventory", "shop-floor", new HashSet<string>(), false)
        };
        entities.AddRange(environment.Select(item => new SceneEntity(
            item.Id, item.Id.Replace("surps.shop.environment.", string.Empty, StringComparison.Ordinal),
            "shop-floor", new HashSet<string>())));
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
        var sourceRevision = RequiredEnvironment("SURPS_SOURCE_REVISION");
        var runtimeArtifact = WalkableShopRuntimeSceneArtifact.Create(
            session,
            "visitor",
            catalogueBytes,
            await File.ReadAllBytesAsync(layoutPath),
            sourceRevision);
        instances = runtimeArtifact.Instances.Select(item => new LayoutInstance(
            item.SceneEntityId,
            item.BookId,
            item.Facing,
            item.Position.X,
            item.Position.Y,
            item.Position.Z)).ToArray();
        if (!runtimeArtifact.IsCurrent(session, "visitor", catalogueBytes))
            throw new InvalidOperationException("The SURPS runtime scene artifact became stale before Renderer frame preparation.");

        var projection = session.Observe("visitor");
        var observed = projection.Entities.ToDictionary(item => item.Id, StringComparer.Ordinal);
        if (instances.Any(item => !observed.TryGetValue(item.SceneEntityId, out var visible) ||
            !visible.AvailableActions.Contains("inspect", StringComparer.Ordinal) ||
            !visible.AvailableActions.Contains("take", StringComparer.Ordinal)) ||
            environment.Any(item => !observed.ContainsKey(item.Id)))
            throw new InvalidOperationException("The authoritative SURPS projection lost a visible environment or display identity/affordance.");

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

        var observerRevision = 1L;
        var evaluationTime = DateTimeOffset.UnixEpoch;
        var bucketNames = environment.Select(item => item.Id)
            .Concat(instances.Select(item => item.SceneEntityId))
            .ToArray();
        var buckets = bucketNames.SelectMany(name => new[]
        {
            new EventHorizonBucket(name, interactive, interactive.UpdatesPerSecond),
            new EventHorizonBucket(name, near, near.UpdatesPerSecond),
            new EventHorizonBucket(name, distant, distant.UpdatesPerSecond),
            new EventHorizonBucket(name, semantic, semantic.UpdatesPerSecond)
        }).ToArray();
        using var coordinator = new ObserverRepresentationCoordinator(
            policy, buckets, "surps-shop-visitor");
        var pendingRefreshes = new List<(EventHorizonBucket Bucket, BucketRefreshTicket Ticket)>();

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
        foreach (var category in categories.Values.Concat(["Architecture", "Wood", "Gold"]).Distinct(StringComparer.Ordinal))
        {
            var id = new RenderResourceId(StableId("material:surps.shop.category:" + category));
            if (!materialIds.TryAdd(category, id))
                throw new InvalidOperationException("Duplicate SURPS category material identity.");
            var color = CategoryColor(category);
            colors.Add(category, color);
            resourceCatalog.SetMaterial(new VisualizerResourceId(id.Value), new VisualizerMaterial(1, color));
            renderResources.Add(new RenderSceneResource(id, RenderSceneResourceKind.Material, projection.Revision));
        }

        foreach (var item in environment)
        {
            var distance = Vector3.Distance(observerPosition, item.Position);
            var evaluation = coordinator.Evaluate(
                distance,
                projection.Revision,
                observerRevision,
                evaluationTime,
                minimumRepresentation: RepresentationTarget.Semantic,
                bucketName: item.Id);
            var ticket = evaluation.RefreshTicket ??
                throw new InvalidOperationException($"Renderer did not issue a refresh ticket for shop environment '{item.Id}'.");
            pendingRefreshes.Add((evaluation.Bucket, ticket));
            var representation = Enum.Parse<RendererRepresentation>(evaluation.Decision.Representation.ToString(), ignoreCase: false);
            var entityId = new RenderEntityId(StableId("entity:" + item.Id));
            var transform = Matrix4x4.CreateScale(item.Scale) * Matrix4x4.CreateTranslation(item.Position);
            renderEntities.Add(new RenderSceneEntity(
                entityId, "surps.shop.environment." + item.Category.ToLowerInvariant(),
                transform, geometryId, materialIds[item.Category], geometry.Indices.Count,
                0, 0, representation));
        }

        foreach (var instance in instances)
        {
            var distance = Vector3.Distance(observerPosition, new Vector3(instance.X, instance.Y, instance.Z));
            var evaluation = coordinator.Evaluate(
                distance,
                projection.Revision,
                observerRevision,
                evaluationTime,
                minimumRepresentation: RepresentationTarget.Semantic,
                bucketName: instance.SceneEntityId);
            var ticket = evaluation.RefreshTicket ??
                throw new InvalidOperationException($"Renderer did not issue a refresh ticket for book display '{instance.SceneEntityId}'.");
            pendingRefreshes.Add((evaluation.Bucket, ticket));
            var representation = Enum.Parse<RendererRepresentation>(evaluation.Decision.Representation.ToString(), ignoreCase: false);
            var entityId = new RenderEntityId(StableId("entity:" + instance.SceneEntityId));
            var facingRotation = instance.Facing switch
            {
                "north" => 0f,
                "south" => MathF.PI,
                "east" => -MathF.PI / 2f,
                "west" => MathF.PI / 2f,
                _ => throw new InvalidOperationException($"Unsupported book-cover facing '{instance.Facing}'.")
            };
            var transform = Matrix4x4.CreateScale(.30f, .66f, .28f) *
                Matrix4x4.CreateRotationY(facingRotation) *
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

        var sourceRevisionToken = $"surps:{sourceRevision}:catalogue-sha256:{digest}";
        var snapshot = new RenderSceneSnapshot(
            SourceId,
            projection.Revision,
            "surps.shop-floor",
            "metres",
            renderEntities,
            renderResources,
            sourceRevisionToken);
        var presentationRequest = new ObserverPresentationRequest(
            ObserverId,
            SourceId,
            projection.Revision,
            snapshot.CoordinateFrame,
            snapshot.SpatialUnit,
            ObserverPresentationMode.NaturalOpaque,
            PerceptionChannel.Visible);
        var presentation = new ObserverPresentationFrame(snapshot, view, presentationRequest, observerRevision);
        var frame = presentation.Frame;
        if (!presentation.Request.Matches(snapshot) || frame.ObserverId != ObserverId || frame.ObserverRevision != observerRevision)
            throw new InvalidOperationException("Renderer rejected or altered the source-bound visitor presentation handoff.");

        var adapter = new RendererFrameAdapter();
        var adapted = adapter.AdaptWithProvenance(frame);
        if (!adapted.HasSourceProvenance || !adapted.HasObserverProvenance ||
            adapted.SourceId != SourceId || adapted.ObserverId != ObserverId ||
            adapted.SourceRevision != projection.Revision ||
            adapted.ObserverRevision != observerRevision ||
            adapted.Frame.Commands.Count != renderEntities.Count ||
            adapted.Frame.Commands.Select(command => command.Entity.Value).Distinct().Count() != renderEntities.Count)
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
        // A bucket becomes reusable only after its representation has reached the exported
        // Visualize submission. A failed export leaves every refresh ticket uncompleted.
        foreach (var pending in pendingRefreshes)
        {
            if (!pending.Bucket.TryCompleteRefresh(pending.Ticket, evaluationTime.AddMilliseconds(1)))
                throw new InvalidOperationException($"Renderer rejected completed output for bucket '{pending.Bucket.Name}'.");
        }
        Console.WriteLine($"Renderer → Visualize browser frame: {output}");
        Console.WriteLine($"Source={adapted.SourceId}@{adapted.SourceRevision}; observer={adapted.ObserverId}@{adapted.ObserverRevision}; bucketRefreshes={pendingRefreshes.Count}; commands={adapted.Frame.Commands.Count}; bookDisplays={instances.Length}; environment={environment.Length}; materials={materialIds.Count}");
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

    private static EnvironmentInstance[] BuildEnvironment() =>
    [
        new("surps.shop.environment.floor", "Architecture", new Vector3(0,-.18f,0), new Vector3(23.5f,.35f,25.0f)),
        new("surps.shop.environment.wall.left", "Architecture", new Vector3(-11.85f,2.5f,0), new Vector3(.3f,5f,25f)),
        new("surps.shop.environment.wall.right", "Architecture", new Vector3(11.85f,2.5f,0), new Vector3(.3f,5f,25f)),
        new("surps.shop.environment.wall.back", "Architecture", new Vector3(0,2.5f,-12.5f), new Vector3(23.5f,5f,.3f)),
        new("surps.shop.environment.wall.front", "Architecture", new Vector3(0,2.5f,12.5f), new Vector3(23.5f,5f,.3f)),
        new("surps.shop.environment.shelf.left.body", "Wood", new Vector3(-10.7f,2.05f,0), new Vector3(1.05f,4.1f,21)),
        new("surps.shop.environment.shelf.right.body", "Wood", new Vector3(10.7f,2.05f,0), new Vector3(1.05f,4.1f,21)),
        new("surps.shop.environment.shelf.front.body", "Wood", new Vector3(0,2.05f,10.7f), new Vector3(21,4.1f,1.05f)),
        new("surps.shop.environment.shelf.back.body", "Wood", new Vector3(0,2.05f,-10.7f), new Vector3(21,4.1f,1.05f)),
        ..Enumerable.Range(0,4).SelectMany(level => new[]
        {
            new EnvironmentInstance($"surps.shop.environment.shelf.left.level.{level}", "Gold",
                new Vector3(-10.7f,.65f+level*1.0f,0), new Vector3(1.12f,.10f,21.05f)),
            new EnvironmentInstance($"surps.shop.environment.shelf.right.level.{level}", "Gold",
                new Vector3(10.7f,.65f+level*1.0f,0), new Vector3(1.12f,.10f,21.05f)),
            new EnvironmentInstance($"surps.shop.environment.shelf.front.level.{level}", "Gold",
                new Vector3(0,.65f+level*1.0f,10.7f), new Vector3(21.05f,.10f,1.12f)),
            new EnvironmentInstance($"surps.shop.environment.shelf.back.level.{level}", "Gold",
                new Vector3(0,.65f+level*1.0f,-10.7f), new Vector3(21.05f,.10f,1.12f))
        }),
        new("surps.shop.environment.shelf.left.front", "Wood", new Vector3(-10.7f,2.05f,-10.3f), new Vector3(1.08f,4.1f,.14f)),
        new("surps.shop.environment.shelf.left.rear", "Wood", new Vector3(-10.7f,2.05f,10.3f), new Vector3(1.08f,4.1f,.14f)),
        new("surps.shop.environment.shelf.right.front", "Wood", new Vector3(10.7f,2.05f,-10.3f), new Vector3(1.08f,4.1f,.14f)),
        new("surps.shop.environment.shelf.right.rear", "Wood", new Vector3(10.7f,2.05f,10.3f), new Vector3(1.08f,4.1f,.14f)),
        new("surps.shop.environment.table.base", "Wood", new Vector3(0,1.08f,-1.5f), new Vector3(7.0f,.30f,5.2f)),
        new("surps.shop.environment.table.surface", "Gold", new Vector3(0,1.27f,-1.5f), new Vector3(6.7f,.05f,4.9f)),
        new("surps.shop.environment.checkout.counter", "Wood", new Vector3(7.0f,1.05f,7.2f), new Vector3(3.8f,1.8f,1.25f)),
        new("surps.shop.environment.checkout.register", "Gold", new Vector3(6.6f,2.02f,6.95f), new Vector3(.9f,.16f,.62f)),
        new("surps.shop.environment.digiten.body", "Architecture", new Vector3(7.9f,1.75f,6.65f), new Vector3(.62f,1.05f,.38f)),
        new("surps.shop.environment.digiten.head", "Gold", new Vector3(7.9f,2.48f,6.65f), new Vector3(.48f,.48f,.48f)),
        new("surps.shop.environment.digiten.arm.left", "Architecture", new Vector3(7.48f,1.92f,6.65f), new Vector3(.18f,.82f,.22f)),
        new("surps.shop.environment.digiten.arm.right", "Architecture", new Vector3(8.32f,1.92f,6.65f), new Vector3(.18f,.82f,.22f)),
        new("surps.shop.environment.shelf.island.left", "Wood", new Vector3(-4.5f,1.85f,0), new Vector3(.75f,3.7f,7.5f)),
        new("surps.shop.environment.shelf.island.right", "Wood", new Vector3(4.5f,1.85f,0), new Vector3(.75f,3.7f,7.5f))
    ];

    private static Vector4 CategoryColor(string category)
    {
        if (category == "Architecture") return new Vector4(.31f,.34f,.29f,1);
        if (category == "Wood") return new Vector4(.30f,.19f,.11f,1);
        if (category == "Gold") return new Vector4(.73f,.54f,.27f,1);
        var colors = new[]
        {
            new Vector4(.24f,.72f,.91f,1), new Vector4(.35f,.78f,.58f,1),
            new Vector4(.91f,.65f,.31f,1), new Vector4(.68f,.54f,.91f,1),
            new Vector4(.87f,.48f,.49f,1), new Vector4(.49f,.68f,.83f,1)
        };
        return colors[(int)(StableId("category:" + category) % (ulong)colors.Length)];
    }

    private sealed record LayoutInstance(string SceneEntityId, string BookId, string Facing, float X, float Y, float Z);
    private sealed record EnvironmentInstance(string Id, string Category, Vector3 Position, Vector3 Scale);
}
