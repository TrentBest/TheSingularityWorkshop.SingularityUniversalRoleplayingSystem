using System.Text.Json;
using TheSingularityWorkshop.FSM_UserIO;
using TheSingularityWorkshop.SURPS.Core;

if (args.Length != 1 || args[0] != "--self-test")
{
    Console.Error.WriteLine("Usage: SurpsUserIoInteractionProof --self-test");
    Environment.ExitCode = 64;
    return;
}

var session = CreateShopSession();
var sourceRevision = Environment.GetEnvironmentVariable("FSM_USERIO_SOURCE_REVISION") ?? "local-checkout";
var visitor = "shop-visitor";

var outOfRange = Submit(session, CreateBookAction(
    session, visitor, "surps.scene.book.take", "book.take", "surps.core.spying", "inventory", null, Guid.Parse("10000000-0000-0000-0000-000000000001")), withinRange: false);
Require(outOfRange.Feedback.Kind == FeedbackKind.Rejected, "Out-of-range inspection/action was not rejected.");
Require(session.Revision == 0, "A rejected out-of-range action mutated the scene.");

var take = Submit(session, CreateBookAction(
    session, visitor, "surps.scene.book.take", "book.take", "surps.core.spying", "inventory", null, Guid.Parse("10000000-0000-0000-0000-000000000002")), withinRange: true);
Require(take.Feedback.Kind == FeedbackKind.Accepted, "Host did not accept the valid take proposal for adjudication.");
Require(take.Proposal?.Intent.Status == IntentStatus.PendingAdjudication, "Take did not remain a proposal.");
Require(session.Revision == 0, "Proposal changed the scene before adjudication.");
Require(session.Observe(visitor).Entities.Single(x => x.Id == "surps.core.spying").ParentId == "shelf", "Book moved before adjudication.");

var takeCommit = session.Adjudicate(take.Proposal!.Intent.Id, true, "sample-referee", "The visitor can reach and take the sourcebook.");
Require(takeCommit.Intent.Status == IntentStatus.Committed, "Adjudicated take did not commit.");
Require(session.Observe(visitor).Entities.Single(x => x.Id == "surps.core.spying").ParentId == "inventory", "Committed take did not update the inventory parent.");

var open = Submit(session, CreateBookAction(
    session, visitor, "surps.scene.book.open", "book.open", "surps.core.spying", null, null, Guid.Parse("10000000-0000-0000-0000-000000000003")), withinRange: true);
Require(open.Proposal?.Intent.Status == IntentStatus.PendingAdjudication, "Open did not become a pending SURPS proposal.");
var openCommit = session.Adjudicate(open.Proposal!.Intent.Id, true, "sample-referee", "The selected book may be opened.");
Require(openCommit.Intent.Status == IntentStatus.Committed, "Adjudicated open did not commit.");
Require(session.Observe(visitor).Entities.Single(x => x.Id == "surps.core.spying").IsOpen, "Book open state was not committed.");

var stale = Submit(session, CreateBookAction(
    session, visitor, "surps.scene.book.turn-spread", "book.turn-page", "surps.core.spying", null, 2, Guid.Parse("10000000-0000-0000-0000-000000000004"), expectedRevision: 1), withinRange: true);
Require(stale.Proposal?.Intent.Status == IntentStatus.Stale, "Stale source revision was not rejected by SceneSession.");
Require(session.Revision == 2, "Stale proposal changed the scene revision.");

var wrongSession = CreateBookAction(
    session, visitor, "surps.scene.book.take", "book.take", "surps.core.spying", "inventory", null, Guid.Parse("10000000-0000-0000-0000-000000000005"),
    sessionId: Guid.NewGuid());
var wrongSessionResult = Submit(session, wrongSession, withinRange: true);
Require(wrongSessionResult.Feedback.Kind == FeedbackKind.Rejected && wrongSessionResult.Proposal is null, "Mismatched session identity was not rejected at the host boundary.");

Console.WriteLine("SURPS × FSM_UserIO first-person interaction consumer proof");
Console.WriteLine($"FSM_UserIO source: {sourceRevision}");
Console.WriteLine($"Session: {session.SessionId}; final revision: {session.Revision}");
Console.WriteLine($"UserIO intent: {take.Interaction.Intent.Name}; correlation: {take.Interaction.Context.CorrelationId}");
Console.WriteLine($"Source observation: {take.Interaction.Observation?.Name} / {take.Interaction.Observation?.Source}");
Console.WriteLine("Verified: source-neutral UserIO envelope is checked by the host before SURPS receives a proposal.");
Console.WriteLine("Verified: proximity, participant/session binding, and payload schema are host-owned gates.");
Console.WriteLine("Verified: SceneSession proposal does not mutate; referee adjudication commits take/open.");
Console.WriteLine("Verified: stale revisions and mismatched session identities fail closed.");
Console.WriteLine("Boundary: this is a compile/run consumer proof, not the browser FPS runtime adapter or durable host.");

static SceneSession CreateShopSession()
{
    var actions = new[]
    {
        new SceneAction("book.take", "manipulate", RequiresReferee: true, SceneActionEffect.TakeIntoInventory),
        new SceneAction("book.open", "read", RequiresReferee: true, SceneActionEffect.OpenBook),
        new SceneAction("book.turn-page", "read", RequiresReferee: true, SceneActionEffect.TurnBookSpread)
    };
    return new SceneSession(
    [
        new SceneEntity("world", "Shop", "world", new HashSet<string>(), IsPlayerVisible: false),
        new SceneEntity("shelf", "Sourcebook Shelf", "world", new HashSet<string>()),
        new SceneEntity("inventory", "Visitor Inventory", "world", new HashSet<string>(), IsPlayerVisible: false),
        new SceneEntity("surps.core.spying", "CORE Spying", "shelf",
            new HashSet<string> { "book.take", "book.open", "book.turn-page" }, PageCount: 4)
    ],
    [new SceneActor("shop-visitor", "inventory", new HashSet<string> { "manipulate", "read" })],
    actions);
}

static SemanticInteraction CreateBookAction(
    SceneSession session,
    string participantId,
    string intentName,
    string actionId,
    string entityId,
    string? destinationId,
    int? pageDelta,
    Guid correlationId,
    long? expectedRevision = null,
    Guid? sessionId = null)
{
    var proposal = new SceneActionProposal(entityId, actionId, expectedRevision ?? session.Revision, destinationId, pageDelta);
    return new SemanticInteraction(
        new SemanticIntent(intentName),
        new InteractionContext(correlationId, participantId, sessionId ?? session.SessionId),
        new SemanticObservation("browser.pointer.activate", DateTimeOffset.UnixEpoch, "shop-browser-adapter", Confidence: 1d),
        new SemanticExpression("scene.action.proposal", DateTimeOffset.UnixEpoch, "surps-consumer-adapter"),
        new SemanticPayload("application/json", "surps.scene-action-proposal.v1", JsonSerializer.SerializeToUtf8Bytes(proposal)));
}

static AdapterResult Submit(SceneSession session, SemanticInteraction interaction, bool withinRange)
{
    if (interaction.Context.SessionId != session.SessionId || interaction.Context.ParticipantId != "shop-visitor")
        return Reject(interaction, "Host rejected an unknown participant or session.");

    if (!withinRange)
        return Reject(interaction, "Host rejected the interaction because the target is outside the interaction range.");

    if (interaction.Payload is null
        || interaction.Payload.MediaType != "application/json"
        || interaction.Payload.Schema != "surps.scene-action-proposal.v1")
        return Reject(interaction, "Host rejected an unknown SURPS action payload schema.");

    var proposal = JsonSerializer.Deserialize<SceneActionProposal>(interaction.Payload.Data.Span);
    if (proposal is null || !IntentMatchesAction(interaction.Intent.Name, proposal.ActionId))
        return Reject(interaction, "Host rejected a malformed or mismatched semantic action.");

    try
    {
        var result = session.Propose(
            interaction.Context.CorrelationId,
            interaction.Context.ParticipantId!,
            proposal.EntityId,
            proposal.ActionId,
            proposal.ExpectedRevision,
            proposal.DestinationEntityId,
            proposal.PageDelta);
        var kind = result.Intent.Status == IntentStatus.PendingAdjudication ? FeedbackKind.Accepted : FeedbackKind.Rejected;
        return new AdapterResult(
            interaction,
            new SemanticFeedback(interaction.Context.CorrelationId, kind,
                kind == FeedbackKind.Accepted
                    ? "Host accepted the proposal for SURPS adjudication; no scene mutation has occurred."
                    : "SURPS rejected or marked the proposal stale; no scene mutation has occurred."),
            result);
    }
    catch (Exception error) when (error is ArgumentException or InvalidOperationException or KeyNotFoundException)
    {
        return Reject(interaction, "Host adapter rejected the proposal: " + error.Message);
    }
}

static bool IntentMatchesAction(string intentName, string actionId) => (intentName, actionId) switch
{
    ("surps.scene.book.take", "book.take") => true,
    ("surps.scene.book.open", "book.open") => true,
    ("surps.scene.book.turn-spread", "book.turn-page") => true,
    _ => false
};

static AdapterResult Reject(SemanticInteraction interaction, string message) =>
    new(interaction, new SemanticFeedback(interaction.Context.CorrelationId, FeedbackKind.Rejected, message), null);

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

internal sealed record SceneActionProposal(
    string EntityId,
    string ActionId,
    long ExpectedRevision,
    string? DestinationEntityId,
    int? PageDelta);

internal sealed record AdapterResult(
    SemanticInteraction Interaction,
    SemanticFeedback Feedback,
    IntentResult? Proposal);
