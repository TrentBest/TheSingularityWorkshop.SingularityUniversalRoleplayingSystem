using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TheSingularityWorkshop.Economy;

var root = Directory.GetCurrentDirectory();
var backlogPath = Path.Combine(root, ".surps", "rulebook-backlog.json");
var outputPath = Path.Combine(root, "docs", "assets", "economy-shop-catalog.json");
var provenancePath = Path.Combine(root, "docs", "assets", "economy-source-provenance.json");
if (!File.Exists(backlogPath))
    throw new FileNotFoundException("Canonical SURPS rulebook backlog was not found.", backlogPath);

using var source = JsonDocument.Parse(File.ReadAllText(backlogPath));
var books = source.RootElement.GetProperty("books").EnumerateArray().ToArray();
var owner = new EconomyEntityId(StableGuid("surps.economy.owner"));
var products = new List<CommerceItem>(books.Length);
for (var index = 0; index < books.Length; index++)
{
    var book = books[index];
    var id = RequiredString(book, "id");
    var title = RequiredString(book, "title");
    var category = OptionalString(book, "category") ?? "Reference";
    var status = OptionalString(book, "status") ?? "proposed";
    var lod = book.TryGetProperty("lod", out var lodValue) && lodValue.TryGetInt32(out var parsedLod) ? parsedLod : 0;
    var url = OptionalString(book, "bookUrl");
    var tags = new List<string> { "surps:book", $"surps:book-id={id}", $"surps:publication-status={status}", $"surps:lod={lod}", $"surps:catalog-order={index:D4}" };
    foreach (var (field, tag) in new[] { ("ownerRepository", "surps:owner-repository"), ("sourcePath", "surps:source-path"), ("descriptorPath", "surps:descriptor-path") })
        if (OptionalString(book, field) is { } value) tags.Add($"{tag}={value}");

    Uri? externalReference = null;
    if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out var parsed)) externalReference = parsed;
    products.Add(new CommerceItem(
        new CommerceItemId(StableGuid("surps.book:" + id)),
        owner,
        title,
        new Money(55m + lod * 25m + (index % 7) * 5m, "SCR"),
        externalReference: externalReference,
        kind: CommerceProductKind.Digital,
        description: OptionalString(book, "scope"),
        category: category,
        tags: tags,
        catalogState: externalReference is null ? CommerceCatalogEntryState.Draft : CommerceCatalogEntryState.Active));
}

var shop = new EconomyShop(StableGuid("surps.economy.shop"), owner, "SURPS Game Store", products);
var json = CreatorShopCatalog.Export(shop);
var imported = CreatorShopCatalog.Import(json, shop);
if (!ReferenceEquals(imported, shop) || !string.Equals(CreatorShopCatalog.Export(imported), json, StringComparison.Ordinal))
    throw new InvalidOperationException("Economy creator catalog round-trip did not preserve its canonical snapshot.");

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, json + Environment.NewLine, new UTF8Encoding(false));
var provenance = new
{
    schema = "urn:the-singularity-workshop:surps:economy-source-provenance",
    schemaVersion = 1,
    surpsSourceRevision = Environment.GetEnvironmentVariable("SURPS_SOURCE_REVISION") ?? "unavailable",
    economySourceRevision = Environment.GetEnvironmentVariable("ECONOMY_SOURCE_REVISION") ?? "unavailable",
    economyProject = "dependencies/TheSingularityWorkshop.Economy/TheSingularityWorkshop.Economy.csproj",
    economyCatalogSchema = CreatorShopCatalog.SchemaId,
    economyCatalogSchemaVersion = CreatorShopCatalog.CurrentSchemaVersion,
    shopId = shop.Id,
    productCount = shop.Products.Count,
    source = ".surps/rulebook-backlog.json",
    generatedAt = "build-time"
};
File.WriteAllText(provenancePath, JsonSerializer.Serialize(provenance, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine, new UTF8Encoding(false));
Console.WriteLine($"Generated Economy CreatorShopCatalog: {shop.Products.Count} SURPS books; schema v{CreatorShopCatalog.CurrentSchemaVersion}.");

static Guid StableGuid(string value) => new(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 16));
static string RequiredString(JsonElement element, string name) =>
    OptionalString(element, name) is { Length: > 0 } value && !string.IsNullOrWhiteSpace(value)
        ? value : throw new InvalidDataException($"A SURPS book requires '{name}'.");
static string? OptionalString(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
