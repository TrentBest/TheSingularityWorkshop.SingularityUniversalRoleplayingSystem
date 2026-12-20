using System.Numerics;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.SURPS.Core;

const int width = 1440;
const int height = 900;
const int columns = 12;
const string sourceId = "surps.game-shop.catalogue";
var root = FindRepositoryRoot();
var cataloguePath = Path.Combine(root, "docs", "assets", "game-store-catalog.json");
var outputPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(root, "docs", "assets", "generated", "surps-catalogue-shop.svg");
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
var manifestPath = Path.ChangeExtension(outputPath, ".manifest.json");

using var catalogueDocument = JsonDocument.Parse(await File.ReadAllTextAsync(cataloguePath));
var catalogueRoot = catalogueDocument.RootElement;
if (catalogueRoot.GetProperty("schemaVersion").GetInt32() != 1)
    throw new InvalidOperationException("Unsupported SURPS shop catalogue schema.");
var books = catalogueRoot.GetProperty("books").EnumerateArray().Select(book => new Book(
    Required(book, "id"), Required(book, "title"), Required(book, "category"),
    Optional(book, "status") ?? "unknown", book.TryGetProperty("lod", out var lod) ? lod.GetInt32() : 0,
    Optional(book, "bookUrl"))).ToArray();
if (books.Length == 0)
    throw new InvalidOperationException("The canonical shop projection contains no books.");
if (books.Select(book => book.Id).Distinct(StringComparer.Ordinal).Count() != books.Length)
    throw new InvalidOperationException("The shop catalogue contains duplicate canonical book IDs.");

var entities = new List<SceneEntity>
{
    new("world", "SURPS world", "world", new HashSet<string>(), false),
    new("shop-floor", "SURPS sourcebook shop", "world", new HashSet<string> { "inspect" }),
    new("visitor-inventory", "Visitor inventory", "shop-floor", new HashSet<string>(), false)
};
entities.AddRange(books.Select(book => new SceneEntity(
    book.Id, book.Title, "shop-floor", new HashSet<string> { "inspect" })));
var session = new SceneSession(
    entities,
    [new SceneActor("visitor", "visitor-inventory", new HashSet<string>())],
    [new SceneAction("inspect", string.Empty)]);
var projection = session.Observe("visitor");
var observedBooks = projection.Entities
    .Where(entity => books.Any(book => string.Equals(book.Id, entity.Id, StringComparison.Ordinal)))
    .ToDictionary(entity => entity.Id, StringComparer.Ordinal);
if (observedBooks.Count != books.Length ||
    observedBooks.Values.Any(entity => !entity.AvailableActions.Contains("inspect", StringComparer.Ordinal)))
    throw new InvalidOperationException("The authoritative SURPS scene projection lost a book identity or inspect affordance.");

var geometryId = new RenderResourceId(1);
var resources = new VisualizerResourceCatalog();
var vertices = new[]
{
    Vertex(new Vector3(-0.5f, -0.72f, 0)),
    Vertex(new Vector3(-0.5f, 0.72f, 0)),
    Vertex(new Vector3(0.5f, 0.72f, 0)),
    Vertex(new Vector3(0.5f, -0.72f, 0))
};
var geometry = new VisualizerGeometry(1, vertices, [0, 1, 2, 0, 2, 3]);
resources.SetGeometry(new VisualizerResourceId(geometryId.Value), geometry);

var sceneEntities = new List<RenderSceneEntity>(books.Length);
var sceneResources = new List<RenderSceneResource>
{
    new(geometryId, RenderSceneResourceKind.Geometry, projection.Revision)
};
var entityIds = new HashSet<ulong>();
var resourceIds = new HashSet<ulong> { geometryId.Value };
var labels = new List<string>(books.Length);
var coverDetails = new List<string>(books.Length);

for (var index = 0; index < books.Length; index++)
{
    var book = books[index];
    var observed = observedBooks[book.Id];
    var entityId = new RenderEntityId(StableId("entity:" + observed.Id));
    var materialId = new RenderResourceId(StableId("material:" + book.Id));
    if (!entityIds.Add(entityId.Value) || !resourceIds.Add(materialId.Value))
        throw new InvalidOperationException($"Stable identity collision while projecting '{book.Id}'.");

    var color = CategoryColor(book.Category);
    resources.SetMaterial(new VisualizerResourceId(materialId.Value), new VisualizerMaterial(1, color));
    sceneResources.Add(new RenderSceneResource(materialId, RenderSceneResourceKind.Material, projection.Revision));

    var row = index / columns;
    var column = index % columns;
    var x = -0.91f + column * 0.165f;
    var y = 0.78f - row * 0.18f;
    var transform = Matrix4x4.CreateScale(0.064f, 0.080f, 1f) *
                    Matrix4x4.CreateTranslation(x, y, 0);
    sceneEntities.Add(new RenderSceneEntity(
        entityId, $"surps.book.{book.Category.ToLowerInvariant()}", transform,
        geometryId, materialId, geometry.Indices.Count, 0, 0,
        RendererRepresentation.Interactive));

    var screenX = (x + 1f) * width / 2f;
    var screenCenterY = (1f - y) * height / 2f;
    var screenY = screenCenterY + 0.105f * height / 2f;
    var halfWidth = 0.5f * 0.064f * width / 2f;
    var halfHeight = 0.72f * 0.080f * height / 2f;
    var left = screenX - halfWidth;
    var right = screenX + halfWidth;
    var top = screenCenterY - halfHeight;
    var bottom = screenCenterY + halfHeight;
    var colorHex = ColorHex(color);
    coverDetails.Add($"<line x1=\"{left.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" y1=\"{bottom.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" x2=\"{right.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" y2=\"{top.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" stroke=\"{colorHex}\" stroke-width=\"1.8\"/><line x1=\"{(left + 4).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" y1=\"{(top + 2).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" x2=\"{(left + 4).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" y2=\"{(bottom - 2).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" stroke=\"#253447\" stroke-width=\"1.2\"/>");
    var label = book.Title.Length > 19 ? book.Title[..18] + "…" : book.Title;
    labels.Add($"<text x=\"{screenX.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" y=\"{screenY.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\" text-anchor=\"middle\" font-family=\"system-ui,sans-serif\" font-size=\"8\" fill=\"#d8e1ee\">{SecurityElement.Escape(label)}</text>");
}

var snapshot = new RenderSceneSnapshot(
    sourceId, projection.Revision, "SURPS shop-floor XY", "catalogue-cell",
    sceneEntities, sceneResources);
var frame = snapshot.CreateFrame(new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity));
var adapter = new RendererFrameAdapter();
var adapted = adapter.AdaptWithProvenance(frame);
if (!adapted.HasSourceProvenance || adapted.SourceId != sourceId ||
    adapted.SourceRevision != projection.Revision ||
    adapted.Frame.Commands.Count != books.Length)
    throw new InvalidOperationException("Renderer → Visualize handoff did not preserve source provenance or book draw count.");

var svgOutput = string.Empty;
await using (var backend = new SvgVisualizerBackend(value => svgOutput = value,
    width, height, "#101827"))
await using (var visualizer = new Visualizer(backend, resources))
{
    var result = await visualizer.RenderAsync(frame, adapter);
    if (result.SubmittedDrawCount != books.Length)
        throw new InvalidOperationException("Visualize did not submit every canonical sourcebook.");
}
var categories = books.Select(book => book.Category).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
var legend = categories.Select((category, index) =>
{
    var x = 24 + index * 92;
    var color = ColorHex(CategoryColor(category));
    var shortName = category.Length > 11 ? category[..10] + "…" : category;
    return $"<rect x=\"{x}\" y=\"846\" width=\"7\" height=\"7\" rx=\"1\" fill=\"{color}\"/><text x=\"{x + 11}\" y=\"853\" font-family=\"system-ui,sans-serif\" font-size=\"8\" fill=\"#aebbd0\">{SecurityElement.Escape(shortName)}</text>";
});
var overlay = $"<g id=\"surps-scene-frame\"><text x=\"24\" y=\"25\" font-family=\"system-ui,sans-serif\" font-size=\"17\" font-weight=\"700\" letter-spacing=\"2\" fill=\"#f1f5fb\">SURPS / THE SOURCEBOOK ARCHIVE</text><text x=\"24\" y=\"42\" font-family=\"system-ui,sans-serif\" font-size=\"8\" letter-spacing=\"1.5\" fill=\"#9eafc7\">{books.Length} VOLUMES · {categories.Length} CATEGORIES · PARTICIPANT-VISIBLE SCENE · RENDERER → VISUALIZE</text><g id=\"surps-cover-details\">{string.Concat(coverDetails)}</g><g id=\"surps-book-labels\">{string.Concat(labels)}</g><g id=\"surps-category-legend\">{string.Concat(legend)}</g></g>";
svgOutput = svgOutput.Replace("</svg>", overlay + "</svg>", StringComparison.Ordinal);
await File.WriteAllTextAsync(outputPath, svgOutput);

var manifest = new
{
    schema = "surps.catalogue-scene-proof.v1",
    source = ".surps/rulebook-backlog.json",
    projection = "docs/assets/game-store-catalog.json",
    sourceId,
    sourceRevision = projection.Revision,
    sourceCommits = new
    {
        surps = RequiredEnvironment("SURPS_SOURCE_REVISION"),
        renderer = RequiredEnvironment("RENDERER_SOURCE_REVISION"),
        visualize = RequiredEnvironment("VISUALIZE_SOURCE_REVISION"),
        fsmApi = RequiredEnvironment("FSM_API_SOURCE_REVISION"),
        protocolAi = RequiredEnvironment("PROTOCOL_AI_SOURCE_REVISION"),
        microBundleDomain = RequiredEnvironment("MICROBUNDLE_DOMAIN_SOURCE_REVISION")
    },
    sceneEntityCount = snapshot.Entities.Count,
    resourceCount = snapshot.Resources.Count,
    commandCount = adapted.Frame.Commands.Count,
    backend = "Visualize SvgVisualizerBackend",
    backendClass = "CPU/static SVG artifact; not GPU presentation or a playable host",
    books = books.Select((book, index) => new
    {
        order = index,
        id = book.Id,
        title = book.Title,
        category = book.Category,
        status = book.Status,
        lod = book.Lod,
        entityId = sceneEntities[index].Entity.Value,
        geometryResourceId = sceneEntities[index].Geometry.Value,
        materialResourceId = sceneEntities[index].Material.Value,
        representation = sceneEntities[index].Representation.ToString(),
        book.BookUrl
    }).ToArray()
};
await File.WriteAllTextAsync(manifestPath,
    JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

Console.WriteLine($"SURPS catalogue entries: {books.Length}");
Console.WriteLine($"Scene projection revision: {projection.Revision}");
Console.WriteLine($"Renderer source snapshot: {snapshot.SourceId}@{snapshot.SourceRevision}");
Console.WriteLine($"Adapted Visualize commands: {adapted.Frame.Commands.Count}");
Console.WriteLine($"Visualize SVG/CPU artifact: {outputPath}");
Console.WriteLine($"Identity and resource manifest: {manifestPath}");
await WalkableShopFrameExport.GenerateAsync(root);

static string RequiredEnvironment(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Missing exact source revision environment value '{name}'.");

static string ColorHex(Vector4 color) =>
    $"#{(int)(color.X * 255):X2}{(int)(color.Y * 255):X2}{(int)(color.Z * 255):X2}";

static VisualizerVertex Vertex(Vector3 position) =>
    new(position, Vector3.UnitZ, Vector2.Zero, Vector4.One);

static string Required(JsonElement element, string property) =>
    Optional(element, property) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Catalogue entry is missing '{property}'.");

static string? Optional(JsonElement element, string property) =>
    element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;

static ulong StableId(string value)
{
    var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
    var id = BitConverter.ToUInt64(hash, 0) & 0x7fff_ffff_ffff_ffffUL;
    return id == 0 ? 1UL : id;
}

static Vector4 CategoryColor(string category)
{
    var colors = new[]
    {
        new Vector4(0.24f, 0.72f, 0.91f, 1),
        new Vector4(0.35f, 0.78f, 0.58f, 1),
        new Vector4(0.91f, 0.65f, 0.31f, 1),
        new Vector4(0.68f, 0.54f, 0.91f, 1),
        new Vector4(0.87f, 0.48f, 0.49f, 1),
        new Vector4(0.49f, 0.68f, 0.83f, 1)
    };
    var index = (int)(StableId("category:" + category) % (ulong)colors.Length);
    return colors[index];
}

static string FindRepositoryRoot()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, ".surps", "rulebook-backlog.json")))
            return directory.FullName;
    var current = new DirectoryInfo(Directory.GetCurrentDirectory());
    for (var directory = current; directory is not null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, ".surps", "rulebook-backlog.json")))
            return directory.FullName;
    throw new DirectoryNotFoundException("Could not locate the SURPS repository root.");
}

sealed record Book(string Id, string Title, string Category, string Status, int Lod, string? BookUrl);
