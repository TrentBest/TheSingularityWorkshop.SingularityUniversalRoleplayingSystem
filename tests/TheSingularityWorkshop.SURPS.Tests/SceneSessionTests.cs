using System.Text.Json;
using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class SceneSessionTests
{
    private static SceneSession CreateSession() => new(
        [
            new SceneEntity("world", "World", "world", new HashSet<string>(), false),
            new SceneEntity("room", "Room", "world", new HashSet<string>()),
            new SceneEntity("counter", "Counter", "room", new HashSet<string>()),
            new SceneEntity("inventory", "Player inventory", "room", new HashSet<string>(), false),
            new SceneEntity("knife", "Knife", "counter", new HashSet<string> { "inspect", "take" })
        ],
        [new SceneActor("player", "inventory", new HashSet<string> { "manipulate", "read" })],
        [new SceneAction("inspect", "", true), new SceneAction("take", "manipulate", true, SceneActionEffect.TakeIntoInventory)]);


    [Fact]
    public void ConstructorRejectsParentCyclesWhileAllowingSelfParentWorldRoots()
    {
        var cyclicEntities = new[]
        {
            new SceneEntity("world", "World", "world", new HashSet<string>(), false),
            new SceneEntity("left", "Left", "right", new HashSet<string>()),
            new SceneEntity("right", "Right", "left", new HashSet<string>())
        };

        Assert.Throws<ArgumentException>(() => new SceneSession(
            cyclicEntities,
            [new SceneActor("visitor", "world", new HashSet<string>())],
            Array.Empty<SceneAction>()));

        var validRoot = new SceneSession(
            [new SceneEntity("world", "World", "world", new HashSet<string>(), false)],
            [new SceneActor("visitor", "world", new HashSet<string>())],
            Array.Empty<SceneAction>());
        Assert.Equal(0, validRoot.Observe("visitor").Revision);
    }

    [Fact]
    public void ConstructorCopiesCallerOwnedActionAndCapabilitySets()
    {
        var entityActions = new HashSet<string>(StringComparer.Ordinal) { "take" };
        var actorCapabilities = new HashSet<string>(StringComparer.Ordinal) { "manipulate" };
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("inventory", "Inventory", "world", new HashSet<string>(), false),
                new SceneEntity("token", "Token", "world", entityActions)
            ],
            [new SceneActor("player", "inventory", actorCapabilities)],
            [new SceneAction("take", "manipulate", Effect: SceneActionEffect.TakeIntoInventory)]);

        entityActions.Clear();
        entityActions.Add("unknown");
        actorCapabilities.Clear();
        actorCapabilities.Add("unrelated");

        var observed = session.Observe("player").Entities.Single(x => x.Id == "token");
        Assert.Contains("take", observed.AvailableActions);
        Assert.DoesNotContain("unknown", observed.AvailableActions);

        var proposal = session.Propose(Guid.NewGuid(), "player", "token", "take", session.Revision, "inventory");
        Assert.Equal(IntentStatus.PendingAdjudication, proposal.Intent.Status);
        Assert.Equal(0, session.Revision);
    }

    [Fact]
    public void ProjectionOmitsHiddenEntitiesAndFiltersActionsByCapability()
    {
        var projection = CreateSession().Observe("player");
        Assert.DoesNotContain(projection.Entities, x => x.Id == "inventory");
        Assert.DoesNotContain(projection.Entities, x => x.Id == "world");
        Assert.Contains("take", projection.Entities.Single(x => x.Id == "knife").AvailableActions);
    }

    [Fact]
    public void ProposalDoesNotMutateAndAcceptedTakePreservesIdentity()
    {
        var session = CreateSession();
        var intent = session.Propose(Guid.NewGuid(), "player", "knife", "take", session.Revision, "inventory").Intent;
        Assert.Equal(IntentStatus.PendingAdjudication, intent.Status);
        Assert.Equal("counter", session.Observe("player").Entities.Single(x => x.Id == "knife").ParentId);
        Assert.Equal(0, session.Revision);

        var result = session.Adjudicate(intent.Id, true, "referee", "The player can reach and lift the knife.");
        Assert.Equal(IntentStatus.Committed, result.Intent.Status);
        Assert.Equal("referee", result.Intent.AdjudicatorId);
        Assert.Equal(1, session.Revision);
        var moved = session.Observe("player").Entities.Single(x => x.Id == "knife");
        Assert.Equal("knife", moved.Id);
        Assert.Null(moved.ParentId);
        Assert.DoesNotContain(session.Observe("player").Entities, x => x.ParentId == "inventory");
    }

    [Fact]
    public void StaleProposalAndStaleAdjudicationFailClosed()
    {
        var session = CreateSession();
        Assert.Equal(IntentStatus.Stale, session.Propose(Guid.NewGuid(), "player", "knife", "take", 99, "inventory").Intent.Status);
        var pending = session.Propose(Guid.NewGuid(), "player", "knife", "take", 0, "inventory").Intent;
        var rejected = session.Adjudicate(pending.Id, false, "referee", "Scenario disallows it.");
        Assert.Equal("referee", rejected.Intent.AdjudicatorId);
        var oldRevisionIntent = session.Propose(Guid.NewGuid(), "player", "knife", "take", session.Revision, "inventory").Intent;
        var advancingIntent = session.Propose(Guid.NewGuid(), "player", "knife", "take", session.Revision, "inventory").Intent;
        session.Adjudicate(advancingIntent.Id, true, "referee", "Accepted.");
        Assert.Equal(IntentStatus.Stale, session.Adjudicate(oldRevisionIntent.Id, true, "referee", "Too late.").Intent.Status);
    }

    [Fact]
    public void TakingContainerIntoItsOwnDescendantIsRejectedWithoutMutation()
    {
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), true),
                new SceneEntity("room", "Room", "world", new HashSet<string> { "take" }),
                new SceneEntity("inventory", "Inventory", "room", new HashSet<string>(), false)
            ],
            [new SceneActor("player", "inventory", new HashSet<string> { "manipulate" })],
            [new SceneAction("take", "manipulate", Effect: SceneActionEffect.TakeIntoInventory)]);

        var proposal = session.Propose(Guid.NewGuid(), "player", "room", "take", 0, "inventory").Intent;
        Assert.Equal(IntentStatus.PendingAdjudication, proposal.Status);

        var result = session.Adjudicate(proposal.Id, true, "referee", "Attempted move into nested inventory.");

        Assert.Equal(IntentStatus.Rejected, result.Intent.Status);
        Assert.Equal("referee", result.Intent.AdjudicatorId);
        Assert.Equal(0, session.Revision);
        Assert.Equal("world", session.Observe("player").Entities.Single(x => x.Id == "room").ParentId);
    }

    [Fact]
    public void UnauthorizedActionIsRejectedWithoutChangingRevision()
    {
        var session = new SceneSession(
            [new SceneEntity("room", "Room", "room", new HashSet<string> { "take" })],
            [new SceneActor("visitor", "room", new HashSet<string>())],
            [new SceneAction("take", "manipulate", Effect: SceneActionEffect.TakeIntoInventory)]);
        var result = session.Propose(Guid.NewGuid(), "visitor", "room", "take", 0, "room");
        Assert.Equal(IntentStatus.Rejected, result.Intent.Status);
        Assert.Equal(0, session.Revision);
    }

    [Fact]
    public void BookLifecycleSupportsTakePlaceOpenAndPairedPageTurning()
    {
        var bookActionDefinitions = new[]
        {
            new SceneAction("book.take", "manipulate", Effect: SceneActionEffect.TakeIntoInventory),
            new SceneAction("book.return", "manipulate", Effect: SceneActionEffect.PlaceAtDestination),
            new SceneAction("book.open", "read", Effect: SceneActionEffect.OpenBook),
            new SceneAction("book.close", "read", Effect: SceneActionEffect.CloseBook),
            new SceneAction("book.turn-page", "read", Effect: SceneActionEffect.TurnBookSpread)
        };
        var bookActions = bookActionDefinitions.Select(action => action.Id).ToHashSet(StringComparer.Ordinal);
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("shelf", "Shelf", "world", new HashSet<string>()),
                new SceneEntity("table", "Table", "world", new HashSet<string>()),
                new SceneEntity("inventory", "Player inventory", "world", new HashSet<string>(), false),
                new SceneEntity("book", "SURPS Core Manual", "shelf", bookActions, true, false, 0, 10)
            ],
            [new SceneActor("player", "inventory", new HashSet<string> { "manipulate", "read" })],
            bookActionDefinitions);

        IntentResult Commit(string action, string? destination = null, int? pageDelta = null)
        {
            var proposal = session.Propose(Guid.NewGuid(), "player", "book", action, session.Revision, destination, pageDelta);
            Assert.Equal(IntentStatus.PendingAdjudication, proposal.Intent.Status);
            return session.Adjudicate(proposal.Intent.Id, true, "referee", $"Approved {action}.");
        }

        Assert.Equal(IntentStatus.Committed, Commit("book.take", "inventory").Intent.Status);
        Assert.Null(session.Observe("player").Entities.Single(x => x.Id == "book").ParentId);
        Assert.Equal(IntentStatus.Committed, Commit("book.return", "table").Intent.Status);
        Assert.Equal("table", session.Observe("player").Entities.Single(x => x.Id == "book").ParentId);
        Assert.Equal(IntentStatus.Committed, Commit("book.open").Intent.Status);
        Assert.True(session.Observe("player").Entities.Single(x => x.Id == "book").IsOpen);
        Assert.Equal(IntentStatus.Committed, Commit("book.turn-page", pageDelta: 2).Intent.Status);
        Assert.Equal(2, session.Observe("player").Entities.Single(x => x.Id == "book").CurrentPage);
        Assert.Equal(IntentStatus.Committed, Commit("book.turn-page", pageDelta: -2).Intent.Status);
        Assert.Equal(0, session.Observe("player").Entities.Single(x => x.Id == "book").CurrentPage);
        Assert.Equal(IntentStatus.Committed, Commit("book.close").Intent.Status);
        Assert.False(session.Observe("player").Entities.Single(x => x.Id == "book").IsOpen);
        Assert.Equal(6, session.Revision);
    }

    [Fact]
    public void BookLifecycleRejectsInvalidSpreadAndOpeningNonBooks()
    {
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("book", "Book", "world", new HashSet<string> { "book.open", "book.turn-page" }, true, false, 0, 2),
                new SceneEntity("token", "Token", "world", new HashSet<string> { "book.open" })
            ],
            [new SceneActor("player", "world", new HashSet<string> { "read" })],
            [new SceneAction("book.open", "read", Effect: SceneActionEffect.OpenBook), new SceneAction("book.turn-page", "read", Effect: SceneActionEffect.TurnBookSpread)]);

        var nonBook = session.Propose(Guid.NewGuid(), "player", "token", "book.open", session.Revision);
        Assert.Equal(IntentStatus.Rejected, nonBook.Intent.Status);
        var open = session.Propose(Guid.NewGuid(), "player", "book", "book.open", session.Revision);
        Assert.Equal(IntentStatus.PendingAdjudication, open.Intent.Status);
        session.Adjudicate(open.Intent.Id, true, "referee", "Open.");
        var pastEnd = session.Propose(Guid.NewGuid(), "player", "book", "book.turn-page", session.Revision, pageDelta: 2);
        Assert.Equal(IntentStatus.Rejected, pastEnd.Intent.Status);
        var wrongStride = session.Propose(Guid.NewGuid(), "player", "book", "book.turn-page", session.Revision, pageDelta: 1);
        Assert.Equal(IntentStatus.Rejected, wrongStride.Intent.Status);
        Assert.Equal(1, session.Revision);
    }


    [Fact]
    public void ConstructorRejectsMalformedPairedPageMetadata()
    {
        var actor = new SceneActor("reader", "world", new HashSet<string>());
        var actions = Array.Empty<SceneAction>();
        Assert.Throws<ArgumentException>(() => new SceneSession(
            [new SceneEntity("world", "World", "world", new HashSet<string>(), false), new SceneEntity("odd", "Odd book", "world", new HashSet<string>(), true, false, 0, 5)],
            [actor], actions));
        Assert.Throws<ArgumentException>(() => new SceneSession(
            [new SceneEntity("world", "World", "world", new HashSet<string>(), false), new SceneEntity("closed", "Closed book", "world", new HashSet<string>(), true, false, 2, 2)],
            [actor], actions));
    }


    [Fact]
    public void SnapshotRoundTripPreservesSessionIdentityRevisionAndPendingIntentForResume()
    {
        var original = CreateSession();
        var sessionId = original.SessionId;
        var intentId = Guid.NewGuid();
        var pending = original.Propose(intentId, "player", "knife", "take", original.Revision, "inventory").Intent;
        Assert.Equal(IntentStatus.PendingAdjudication, pending.Status);

        var json = JsonSerializer.Serialize(original.CaptureSnapshot());
        var restoredSnapshot = JsonSerializer.Deserialize<SceneSessionSnapshot>(json);
        Assert.NotNull(restoredSnapshot);
        var resumed = SceneSession.Restore(restoredSnapshot!);

        Assert.Equal(sessionId, resumed.SessionId);
        Assert.Equal(original.Revision, resumed.Revision);
        Assert.Equal(pending, Assert.Single(resumed.Intents));
        Assert.Equal("counter", resumed.Observe("player").Entities.Single(x => x.Id == "knife").ParentId);

        var result = resumed.Adjudicate(intentId, true, "referee", "The player can reach and lift the knife.");
        Assert.Equal(IntentStatus.Committed, result.Intent.Status);
        Assert.Equal(sessionId, resumed.SessionId);
        Assert.Equal(1, resumed.Revision);
        Assert.Equal("knife", resumed.Observe("player").Entities.Single(x => x.Id == "knife").Id);
        Assert.Equal("counter", original.Observe("player").Entities.Single(x => x.Id == "knife").ParentId);
    }

    [Fact]
    public void SnapshotRestoreRejectsDuplicateIntentIdentities()
    {
        var session = CreateSession();
        var intentId = Guid.NewGuid();
        var intent = session.Propose(intentId, "player", "knife", "take", 0, "inventory").Intent;
        var snapshot = session.CaptureSnapshot() with { Intents = [intent, intent] };

        Assert.Throws<ArgumentException>(() => SceneSession.Restore(snapshot));
    }

    [Fact]
    public void SnapshotRestoreRejectsPendingIntentsThatBypassLiveProposalValidation()
    {
        var session = CreateSession();
        var intent = session.Propose(Guid.NewGuid(), "player", "knife", "take", 0, "inventory").Intent;
        var forged = intent with { ActorId = "missing-actor" };
        var snapshot = session.CaptureSnapshot() with { Intents = [forged] };

        Assert.Throws<ArgumentException>(() => SceneSession.Restore(snapshot));
    }

    [Fact]
    public void SnapshotRestoreRejectsDecidedIntentsWithoutDecisionProvenance()
    {
        var session = CreateSession();
        var intent = session.Propose(Guid.NewGuid(), "player", "knife", "take", 0, "inventory").Intent;
        var committed = intent with
        {
            Status = IntentStatus.Committed,
            DecisionReason = "Accepted.",
            AdjudicatorId = null
        };
        var snapshot = session.CaptureSnapshot() with { Intents = [committed] };

        Assert.Throws<ArgumentException>(() => SceneSession.Restore(snapshot));
    }

}