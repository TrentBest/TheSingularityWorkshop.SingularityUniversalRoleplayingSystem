using System.Security;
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
var stockItems = new[]
{
    (Id: "mini-party", Title: "Adventuring Party", Kind: "miniature", Category: "Miniatures", Price: 65m, Description: "Four ready-for-the-road heroes. Virtual miniature set.", Order: 0),
    (Id: "mini-goblin", Title: "Goblin Raiders", Kind: "miniature", Category: "Miniatures", Price: 45m, Description: "A small encounter group for the table.", Order: 1),
    (Id: "mini-dragon", Title: "Ancient Dragon", Kind: "miniature", Category: "Miniatures", Price: 90m, Description: "A large centrepiece creature miniature.", Order: 2),
    (Id: "mini-skeletons", Title: "Skeleton Patrol", Kind: "miniature", Category: "Miniatures", Price: 40m, Description: "Undead patrol tokens for a dungeon scene.", Order: 3),
    (Id: "terrain-dungeon", Title: "Dungeon Room Kit", Kind: "terrain", Category: "Terrain", Price: 70m, Description: "Walls, doors, pillars, and a floor plan.", Order: 4),
    (Id: "terrain-ruins", Title: "Overgrown Ruins", Kind: "terrain", Category: "Terrain", Price: 55m, Description: "Broken stonework and cover for an outdoor encounter.", Order: 5),
    (Id: "terrain-forest", Title: "Forest Clearing", Kind: "terrain", Category: "Terrain", Price: 50m, Description: "Trees, rocks, and a trail crossing.", Order: 6),
    (Id: "terrain-dice", Title: "Dice & Token Set", Kind: "terrain", Category: "Terrain", Price: 35m, Description: "A virtual dice tray and condition markers.", Order: 7)
};
var products = new List<CommerceItem>(books.Length + stockItems.Length);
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
foreach (var stock in stockItems)
{
    var artPath = $"assets/game-store-art/stock/{stock.Id}.svg";
    WriteStockArt(Path.Combine(root, "docs", "assets", "game-store-art", "stock", $"{stock.Id}.svg"), stock.Id, stock.Title);
    var stockProduct = new CommerceItem(
        new CommerceItemId(StableGuid($"surps.stock:{stock.Id}")),
        owner,
        stock.Title,
        new Money(stock.Price, "SCR"),
        kind: CommerceProductKind.Digital,
        description: stock.Description,
        category: stock.Category,
        tags: new[]
        {
            "surps:stock",
            "surps:experience-stock",
            "surps:asset-fidelity=illustrative",
            $"surps:stock-id={stock.Id}",
            $"surps:stock-kind={stock.Kind}",
            $"surps:catalog-order={stock.Order:D3}"
        },
        media: new[]
        {
            new CommerceMediaReference(
                StableGuid($"surps.stock.art:{stock.Id}"),
                new Uri(artPath, UriKind.Relative),
                "image/svg+xml",
                $"{stock.Title} original miniature and terrain artwork")
        },
        catalogState: CommerceCatalogEntryState.Active);
    shop = CreatorShopCatalogEditor.AddProduct(shop, stockProduct);
}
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
    bookProductCount = books.Length,
    experienceStockProductCount = stockItems.Length,
    source = ".surps/rulebook-backlog.json",
    generatedAt = "build-time"
};
File.WriteAllText(provenancePath, JsonSerializer.Serialize(provenance, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine, new UTF8Encoding(false));
Console.WriteLine($"Generated Economy CreatorShopCatalog: {books.Length} SURPS books + {stockItems.Length} experience-owned miniature/terrain sets; schema v{CreatorShopCatalog.CurrentSchemaVersion}.");

static Guid StableGuid(string value) => new(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 16));
static string RequiredString(JsonElement element, string name) =>
    OptionalString(element, name) is { Length: > 0 } value && !string.IsNullOrWhiteSpace(value)
        ? value : throw new InvalidDataException($"A SURPS book requires '{name}'.");
static string? OptionalString(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;


static void WriteStockArt(string path, string id, string title)
{
    var art = id switch
    {
        "mini-party" => """<g fill="#d9c18e" stroke="#33271f" stroke-width="6"><circle cx="85" cy="82" r="24"/><circle cx="160" cy="62" r="24"/><circle cx="235" cy="82" r="24"/><path d="M50 205l10-82 50 0 10 82zM125 190l10-90 50 0 10 90zM200 205l10-82 50 0 10 82z"/></g>""",
        "mini-goblin" => """<g fill="#8bb66f" stroke="#243424" stroke-width="7"><path d="M95 95L25 42l18 90zM225 95l70-53-18 90z"/><circle cx="160" cy="112" r="72"/><path d="M120 190l-20 85h120l-20-85z"/></g><g fill="#f8e5b4"><circle cx="133" cy="112" r="10"/><circle cx="187" cy="112" r="10"/></g>""",
        "mini-dragon" => """<g fill="#b85b42" stroke="#3a241e" stroke-width="7"><path d="M145 145Q45 10 28 45q42 75 55 155Q40 245 30 285q75-15 130-70 55 55 130 70-10-40-53-85 13-80 55-155-17-35-117 100z"/></g><circle cx="145" cy="130" r="7" fill="#ffe3a1"/>""",
        "mini-skeletons" => """<g stroke="#e6ddc6" stroke-width="13" stroke-linecap="round" fill="none"><circle cx="160" cy="66" r="36"/><path d="M160 103v115m-60-70 60 24 60-24m-60 70-45 72m45-72 45 72M120 128l-35-35m95 35 35-35"/></g><g fill="#1f2a25"><circle cx="148" cy="62" r="7"/><circle cx="172" cy="62" r="7"/></g>""",
        "terrain-dungeon" => """<g fill="#8c8b77" stroke="#34352e" stroke-width="7"><path d="M45 70h230v210H45z"/><path d="M100 280V160q60-100 120 0v120z" fill="#28332d"/><path d="M45 115h230M45 190h55m120 0h55M45 240h55m120 0h55" fill="none"/></g>""",
        "terrain-ruins" => """<g fill="#8b8a72" stroke="#38382d" stroke-width="7"><path d="M45 270V125l55-40 45 35v150zM170 270V150l55-35 45 40v115z"/><path d="M70 155h40v45H70zm130 25h40v45h-40z"/></g><path d="M35 285q40-90 70-20t70-10 100 20" fill="none" stroke="#7ca06b" stroke-width="12"/>""",
        "terrain-forest" => """<g fill="#527b51" stroke="#283b2d" stroke-width="6"><path d="M60 230l55-145 55 145zM125 260l55-175 55 175zM205 230l45-120 45 120z"/></g><g fill="#806045"><path d="M105 220h20v75h-20zm65 10h20v65h-20zm65-10h20v75h-20z"/></g>""",
        _ => """<g fill="#e4d3a6" stroke="#51432e" stroke-width="7"><path d="M75 95l85-45 85 45v105l-85 45-85-45z"/><path d="M75 95l85 50 85-50M160 145v100" fill="none"/></g><circle cx="160" cy="145" r="18" fill="#4b654b"/>"""
    };
    var safeTitle = SecurityElement.Escape(title) ?? string.Empty;
    var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 320 320" role="img" aria-labelledby="title"><title id="title">{safeTitle}</title><defs><radialGradient id="bg"><stop stop-color="#8a9a6e"/><stop offset="1" stop-color="#1e3027"/></radialGradient></defs><rect width="320" height="320" rx="24" fill="url(#bg)"/><ellipse cx="160" cy="280" rx="120" ry="18" fill="#111a14" opacity=".55"/>{art}</svg>""";
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, svg, new UTF8Encoding(false));
}
