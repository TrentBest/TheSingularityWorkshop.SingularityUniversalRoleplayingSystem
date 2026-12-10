using System.Text.Json;
using TheSingularityWorkshop.SURPS.Core;

var root = FindRepositoryRoot();
var descriptorPath = Path.Combine(root, "docs", "books", "core-spying.book.json");
using var descriptor = JsonDocument.Parse(await File.ReadAllTextAsync(descriptorPath));
var bookDescriptor = descriptor.RootElement;
var bookId = Required(bookDescriptor, "id");
var bookTitle = Required(bookDescriptor, "title");
var edition = Required(bookDescriptor, "version");

var actionDefinitions = new[]
{
    new SceneAction("book.inspect", "read", Effect: SceneActionEffect.None),
    new SceneAction("book.take", "manipulate", Effect: SceneActionEffect.TakeIntoInventory),
    new SceneAction("book.open", "read", Effect: SceneActionEffect.OpenBook),
    new SceneAction("book.turn-page", "read", Effect: SceneActionEffect.TurnBookSpread),
    new SceneAction("book.close", "read", Effect: SceneActionEffect.CloseBook),
    new SceneAction("book.return", "manipulate", Effect: SceneActionEffect.PlaceAtDestination)
};
var actionIds = actionDefinitions.Select(action => action.Id).ToHashSet(StringComparer.Ordinal);
var session = new SceneSession(
    [
        new SceneEntity("world", "The Workshop", "world", new HashSet<string>(), false),
        new SceneEntity("reading-room", "The Sourcebook Emporium", "world", new HashSet<string>()),
        new SceneEntity("shelf.core", "CORE shelf", "reading-room", new HashSet<string>()),
        new SceneEntity("table.adventure", "Adventure table", "reading-room", new HashSet<string>()),
        new SceneEntity("inventory.visitor", "Visitor inventory", "reading-room", new HashSet<string>(), false),
        new SceneEntity(bookId, bookTitle, "shelf.core", actionIds, true, false, 0, 10)
    ],
    [new SceneActor("visitor", "inventory.visitor", new HashSet<string> { "manipulate", "read" })],
    actionDefinitions,
    sessionId: Guid.Parse("b2f2c91e-4c13-4a63-8e29-000000000001"));

var steps = new List<BookLifecycleStep>();
void Commit(string actionId, string reason, string? destinationId = null, int? pageDelta = null)
{
    var action = actionDefinitions.Single(candidate => candidate.Id == actionId);
    var intentId = Guid.Parse($"00000000-0000-0000-0000-{steps.Count + 1:000000000000}");
    var proposal = session.Propose(intentId, "visitor", bookId, actionId, session.Revision, destinationId, pageDelta);
    if (proposal.Intent.Status != IntentStatus.PendingAdjudication)
        throw new InvalidOperationException($"Proposal '{actionId}' was not pending: {proposal.Intent.DecisionReason}");
    var decision = session.Adjudicate(intentId, true, "surps-proof-referee", reason);
    if (decision.Intent.Status != IntentStatus.Committed)
        throw new InvalidOperationException($"Action '{actionId}' did not commit: {decision.Intent.DecisionReason}");

    var snapshot = session.CaptureSnapshot();
    var book = snapshot.Entities.Single(entity => entity.Id == bookId);
    var parent = snapshot.Entities.Single(entity => entity.Id == book.ParentId);
    steps.Add(new BookLifecycleStep(
        steps.Count + 1,
        actionId,
        action.Effect.ToString(),
        proposal.Intent.Id,
        proposal.Intent.ActorId,
        decision.Intent.AdjudicatorId!,
        proposal.Intent.ExpectedRevision,
        decision.CurrentRevision,
        decision.Intent.Status.ToString(),
        decision.Intent.DecisionReason!,
        book.ParentId,
        parent.Name,
        book.IsOpen,
        book.CurrentPage,
        book.PageCount));
}

Commit("book.inspect", "The visitor inspects the canonical book identity and cover.");
Commit("book.take", "The visitor takes the same book entity from the shelf.", "inventory.visitor");
Commit("book.open", "The visitor opens the page-bearing volume.");
Commit("book.turn-page", "The reader advances one adjacent two-page spread.", pageDelta: 2);
Commit("book.turn-page", "The reader advances one more adjacent two-page spread.", pageDelta: 2);
Commit("book.close", "The visitor closes the volume before returning it.");
Commit("book.return", "The same book entity is returned to its original shelf.", "shelf.core");

var finalBook = session.CaptureSnapshot().Entities.Single(entity => entity.Id == bookId);
if (finalBook.ParentId != "shelf.core" || finalBook.IsOpen || finalBook.CurrentPage != 4)
    throw new InvalidOperationException("The final book state does not match the expected shelf-return lifecycle.");

var trace = new
{
    schema = "surps.book-lifecycle-trace.v1",
    authority = "TheSingularityWorkshop.SURPS.Core.SceneSession",
    source = new
    {
        repository = "TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem",
        descriptor = "docs/books/core-spying.book.json",
        bookId,
        title = bookTitle,
        edition
    },
    session = new
    {
        id = session.SessionId,
        initialRevision = 0,
        finalRevision = session.Revision
    },
    claims = new
    {
        deterministic = true,
        generatedByExecutingDomainCode = true,
        liveBrowserSession = false,
        durablePersistence = false,
        trackedHandInput = false,
        commerceOrOwnershipTransfer = false
    },
    steps,
    finalState = new
    {
        bookId = finalBook.Id,
        parentId = finalBook.ParentId,
        isOpen = finalBook.IsOpen,
        currentPage = finalBook.CurrentPage,
        pageCount = finalBook.PageCount
    }
};

var outputPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(root, "docs", "assets", "generated", "surps-book-lifecycle-trace.json");
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
await File.WriteAllTextAsync(outputPath, JsonSerializer.Serialize(trace, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"SURPS book lifecycle steps: {steps.Count}");
Console.WriteLine($"Scene revision: {session.Revision}");
Console.WriteLine($"Book returned to: {finalBook.ParentId}");
Console.WriteLine($"Generated deterministic C# trace: {outputPath}");

static string Required(JsonElement element, string property) =>
    element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
        ? value.GetString()!
        : throw new InvalidOperationException($"Book descriptor is missing '{property}'.");

static string FindRepositoryRoot()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, "SURPS.sln")) &&
            File.Exists(Path.Combine(directory.FullName, "docs", "books", "core-spying.book.json")))
            return directory.FullName;
    throw new DirectoryNotFoundException("Could not locate the SURPS repository root.");
}

sealed record BookLifecycleStep(
    int Sequence,
    string ActionId,
    string Effect,
    Guid IntentId,
    string ActorId,
    string AdjudicatorId,
    long ExpectedRevision,
    long ResultingRevision,
    string Outcome,
    string Reason,
    string ParentId,
    string ParentName,
    bool IsOpen,
    int CurrentPage,
    int PageCount);
