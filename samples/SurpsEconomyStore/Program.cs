using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TheSingularityWorkshop.Economy;

var root = Directory.GetCurrentDirectory();
var backlogPath = Path.Combine(root, ".surps", "rulebook-backlog.json");
var outputPath = Path.Combine(root, "docs", "assets", "economy-shop-catalog.json");
var artRoot = Path.Combine(root, "docs", "assets", "game-store-art");
if (!File.Exists(backlogPath))
    throw new FileNotFoundException("Run the SURPS backlog projection before the Economy shop generator.", backlogPath);

using var document = JsonDocument.Parse(File.ReadAllText(backlogPath));
var books = document.RootElement.GetProperty("books").EnumerateArray().ToArray();
var owner = new EconomyEntityId(StableGuid("surps.economy.owner"));
var products = new List<CommerceItem>(books.Length + CatalogData.Stock.Length);

for (var index = 0; index < books.Length; index++)
{
    var book = books[index];
    var id = RequiredString(book, "id");
    var title = RequiredString(book, "title");
    var category = OptionalString(book, "category") ?? "Reference";
    var status = OptionalString(book, "status") ?? "proposed";
    var lod = book.TryGetProperty("lod", out var lodValue) && lodValue.TryGetInt32(out var parsedLod) ? parsedLod : 0;
    var scope = OptionalString(book, "scope");
    var bookUrl = OptionalString(book, "bookUrl");
    var ownerRepository = OptionalString(book, "ownerRepository");
    var sourcePath = OptionalString(book, "sourcePath");
    var descriptorPath = OptionalString(book, "descriptorPath");
    var externalReference = !string.IsNullOrWhiteSpace(bookUrl) && Uri.TryCreate(bookUrl, UriKind.RelativeOrAbsolute, out var parsedReference) ? parsedReference : null;
    var slug = Slug(id);
    var coverPath = $"assets/game-store-art/books/{slug}.svg";
    WriteBookCover(Path.Combine(artRoot, "books", $"{slug}.svg"), title, category, lod, id);

    var tags = new List<string>
    {
        "surps:book",
        $"surps:book-id={id}",
        $"surps:publication-status={status}",
        $"surps:lod={lod}",
        $"surps:catalog-order={index:D3}"
    };
    if (ownerRepository is not null) tags.Add($"surps:owner-repository={ownerRepository}");
    if (sourcePath is not null) tags.Add($"surps:source-path={sourcePath}");
    if (descriptorPath is not null) tags.Add($"surps:descriptor-path={descriptorPath}");

    var media = new[]
    {
        new CommerceMediaReference(
            StableGuid($"surps.book.cover:{id}"),
            new Uri(coverPath, UriKind.Relative),
            "image/svg+xml",
            $"{title} sourcebook cover")
    };

    products.Add(new CommerceItem(
        new CommerceItemId(StableGuid($"surps.book:{id}")),
        owner,
        title,
        new Money(55m + lod * 25m + (index % 7) * 5m, "SCR"),
        externalReference: externalReference,
        kind: CommerceProductKind.Digital,
        description: scope,
        category: category,
        tags: tags,
        media: media,
        catalogState: externalReference is null ? CommerceCatalogEntryState.Draft : CommerceCatalogEntryState.Active));
}

var shop = new EconomyShop(
    StableGuid("surps.economy.shop"),
    owner,
    "SURPS Game Store",
    products);

foreach (var stock in CatalogData.Stock)
{
    var artPath = $"assets/game-store-art/stock/{stock.Id}.svg";
    WriteStockArt(Path.Combine(artRoot, "stock", $"{stock.Id}.svg"), stock);
    var stockProduct = new CommerceItem(
        new CommerceItemId(StableGuid($"surps.stock:{stock.Id}")),
        owner,
        stock.Title,
        new Money(stock.Price, "SCR"),
        kind: CommerceProductKind.Physical,
        description: stock.Description,
        category: stock.Category,
        tags: new[]
        {
            "surps:stock",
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
                $"{stock.Title} miniature and terrain artwork")
        },
        catalogState: CommerceCatalogEntryState.Active);
    shop = CreatorShopCatalogEditor.AddProduct(shop, stockProduct);
}

var json = CreatorShopCatalog.Export(shop);
var roundTrip = CreatorShopCatalog.Import(json, shop);
if (!ReferenceEquals(roundTrip, shop))
    throw new InvalidOperationException("Economy shop catalog round-trip did not preserve the canonical shop snapshot.");

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, json + Environment.NewLine, new UTF8Encoding(false));
Console.WriteLine($"Exported Economy CreatorShopCatalog: {shop.Products.Count} products ({books.Length} SURPS books, {CatalogData.Stock.Length} miniature/terrain sets).");
Console.WriteLine($"Shop ID: {shop.Id}; owner ID: {shop.Owner.Value}; schema: {CreatorShopCatalog.SchemaId} v{CreatorShopCatalog.CurrentSchemaVersion}.");

static Guid StableGuid(string value) => new(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 16));

static string RequiredString(JsonElement element, string name)
{
    var value = OptionalString(element, name);
    return !string.IsNullOrWhiteSpace(value)
        ? value
        : throw new InvalidDataException($"A SURPS book is missing required '{name}'.");
}

static string? OptionalString(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;

static string Slug(string value) =>
    Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

static string Xml(string value) => SecurityElement.Escape(value) ?? string.Empty;

static void WriteBookCover(string path, string title, string category, int lod, string stableKey)
{
    var palette = new[] { "#254c55", "#5c3d2e", "#463d62", "#355343", "#6a3d46", "#4b5362" };
    var shade = palette[StableGuid(category).ToByteArray()[0] % palette.Length];
    var lines = Wrap(title, 19).Take(3).ToArray();
    var titleMarkup = string.Join("", lines.Select((line, index) =>
        $"<tspan x=\"48\" dy=\"{(index == 0 ? 0 : 35)}\">{Xml(line)}</tspan>"));
    var motif = StableGuid(stableKey).ToByteArray();
    var cx = 160 + motif[0] % 25 - 12;
    var cy = 185 + motif[1] % 25 - 12;
    var svg = $"""
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 320 440" role="img" aria-labelledby="title desc">
        <title id="title">{Xml(title)}</title><desc id="desc">An original illustrated SURPS sourcebook cover for {Xml(category)}, level of detail {lod}.</desc>
        <defs><linearGradient id="paper" x2="1" y2="1"><stop stop-color="{shade}"/><stop offset="1" stop-color="#111a20"/></linearGradient><linearGradient id="gold" x2="0" y2="1"><stop stop-color="#f7e4ad"/><stop offset="1" stop-color="#b78a4c"/></linearGradient></defs>
        <rect width="320" height="440" rx="8" fill="url(#paper)"/><rect x="13" y="13" width="294" height="414" rx="5" fill="none" stroke="url(#gold)" stroke-width="2"/><path d="M28 28H292M28 412H292" stroke="#e8c98d" opacity=".65"/>
        <g fill="none" stroke="#e8c98d" opacity=".48"><circle cx="{cx}" cy="{cy}" r="76" stroke-width="2"/><circle cx="{cx}" cy="{cy}" r="60"/><circle cx="{cx}" cy="{cy}" r="42"/><path d="M{cx-86} {cy}h172M{cx} {cy-86}v172M{cx-62} {cy-62}l124 124M{cx+62} {cy-62}l-124 124"/></g>
        <path d="M42 55h236" stroke="#e8c98d" stroke-width="3"/><text x="48" y="84" fill="#f1d9a5" font-family="Georgia,serif" font-size="15" letter-spacing="4">SURPS · SOURCEBOOK</text>
        <text x="48" y="292" fill="#fff4d8" font-family="Georgia,serif" font-size="25" font-weight="bold">{titleMarkup}</text>
        <text x="48" y="375" fill="#e7c98f" font-family="system-ui,sans-serif" font-size="13" letter-spacing="2">{Xml(category.ToUpperInvariant())} · LOD {lod}</text>
        <text x="48" y="399" fill="#c4d2c4" font-family="system-ui,sans-serif" font-size="10" letter-spacing="3">THE SINGULARITY WORKSHOP</text>
        </svg>
        """;
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, svg, new UTF8Encoding(false));
}

static IEnumerable<string> Wrap(string text, int width)
{
    var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var line = new StringBuilder();
    foreach (var word in words)
    {
        if (line.Length > 0 && line.Length + word.Length + 1 > width)
        {
            yield return line.ToString();
            line.Clear();
        }
        if (line.Length > 0) line.Append(' ');
        line.Append(word);
    }
    if (line.Length > 0) yield return line.ToString();
}

static void WriteStockArt(string path, StockItem item)
{
    var art = item.Id switch
    {
        "mini-party" => """<g fill="#d9c18e" stroke="#33271f" stroke-width="5"><circle cx="85" cy="82" r="24"/><circle cx="160" cy="62" r="24"/><circle cx="235" cy="82" r="24"/><path d="M50 205l10-82 50 0 10 82zM125 190l10-90 50 0 10 90zM200 205l10-82 50 0 10 82z"/></g>""",
        "mini-goblin" => """<g fill="#8bb66f" stroke="#243424" stroke-width="6"><path d="M95 95L25 42l18 90zM225 95l70-53-18 90z"/><circle cx="160" cy="112" r="72"/><path d="M120 190l-20 85h120l-20-85z"/></g><g fill="#f8e5b4"><circle cx="133" cy="112" r="10"/><circle cx="187" cy="112" r="10"/></g>""",
        "mini-dragon" => """<g fill="#b85b42" stroke="#3a241e" stroke-width="7"><path d="M145 145Q45 10 28 45q42 75 55 155Q40 245 30 285q75-15 130-70 55 55 130 70-10-40-53-85 13-80 55-155-17-35-117 100z"/><path d="M130 130q-10-65 30-88 42 25 30 88l-30 38z"/></g><circle cx="145" cy="130" r="7" fill="#ffe3a1"/>""",
        "mini-skeletons" => """<g stroke="#e6ddc6" stroke-width="13" stroke-linecap="round" fill="none"><circle cx="160" cy="66" r="36"/><path d="M160 103v115m-60-70 60 24 60-24m-60 70-45 72m45-72 45 72M120 128l-35-35m95 35 35-35"/></g><g fill="#1f2a25"><circle cx="148" cy="62" r="7"/><circle cx="172" cy="62" r="7"/></g>""",
        "terrain-dungeon" => """<g fill="#8c8b77" stroke="#34352e" stroke-width="7"><path d="M45 70h230v210H45z"/><path d="M100 280V160q60-100 120 0v120z" fill="#28332d"/><path d="M45 115h230M45 190h55m120 0h55M45 240h55m120 0h55"/></g>""",
        "terrain-ruins" => """<g fill="#8b8a72" stroke="#38382d" stroke-width="7"><path d="M45 270V125l55-40 45 35v150zM170 270V150l55-35 45 40v115z"/><path d="M70 155h40v45H70zm130 25h40v45h-40z"/></g><path d="M35 285q40-90 70-20t70-10 100 20" fill="none" stroke="#7ca06b" stroke-width="12"/>""",
        "terrain-forest" => """<g fill="#527b51" stroke="#283b2d" stroke-width="6"><path d="M60 230l55-145 55 145zM125 260l55-175 55 175zM205 230l45-120 45 120z"/></g><g fill="#806045"><path d="M105 220h20v75h-20zm65 10h20v65h-20zm65-10h20v75h-20z"/></g>""",
        _ => """<g fill="#e4d3a6" stroke="#51432e" stroke-width="7"><path d="M75 95l85-45 85 45v105l-85 45-85-45z"/><path d="M75 95l85 50 85-50M160 145v100"/></g><circle cx="160" cy="145" r="18" fill="#4b654b"/>"""
    };
    var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 320 320" role="img" aria-labelledby="title"><title id="title">{Xml(item.Title)}</title><defs><radialGradient id="bg"><stop stop-color="#8a9a6e"/><stop offset="1" stop-color="#1e3027"/></radialGradient></defs><rect width="320" height="320" rx="24" fill="url(#bg)"/><ellipse cx="160" cy="280" rx="120" ry="18" fill="#111a14" opacity=".55"/>{art}</svg>""";
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, svg, new UTF8Encoding(false));
}

sealed record StockItem(string Id, string Title, string Kind, string Category, decimal Price, string Description, int Order);

static class CatalogData
{
    public static readonly StockItem[] Stock =
    {
    new("mini-party", "Adventuring Party", "miniature", "Miniatures", 65m, "Four ready-for-the-road heroes. Virtual miniature set.", 0),
    new("mini-goblin", "Goblin Raiders", "miniature", "Miniatures", 45m, "A small encounter group for the table.", 1),
    new("mini-dragon", "Ancient Dragon", "miniature", "Miniatures", 90m, "A large centrepiece creature miniature.", 2),
    new("mini-skeletons", "Skeleton Patrol", "miniature", "Miniatures", 40m, "Undead patrol tokens for a dungeon scene.", 3),
    new("terrain-dungeon", "Dungeon Room Kit", "terrain", "Terrain", 70m, "Walls, doors, pillars, and a floor plan.", 4),
    new("terrain-ruins", "Overgrown Ruins", "terrain", "Terrain", 55m, "Broken stonework and cover for an outdoor encounter.", 5),
    new("terrain-forest", "Forest Clearing", "terrain", "Terrain", 50m, "Trees, rocks, and a trail crossing.", 6),
    new("terrain-dice", "Dice & Token Set", "terrain", "Terrain", 35m, "A virtual dice tray and condition markers.", 7)
    };
}
