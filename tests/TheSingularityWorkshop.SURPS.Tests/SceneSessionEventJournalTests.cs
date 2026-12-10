using System.Text.Json;
using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class SceneSessionEventJournalTests
{
    [Fact]
    public void AppendProposalAndAdjudicationBindTheActualSceneResults()
    {
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("room", "Room", "world", new HashSet<string>()),
                new SceneEntity("inventory", "Inventory", "room", new HashSet<string>(), false),
                new SceneEntity("token", "Token", "room", new HashSet<string> { "inventory.acquire" })
            ],
            [new SceneActor("player", "inventory", new HashSet<string> { "manipulate" })],
            [new SceneAction("inventory.acquire", "manipulate", Effect: SceneActionEffect.TakeIntoInventory)]);
        var journal = new SceneSessionEventJournal(session.SessionId);
        var intentId = Guid.NewGuid();
        var proposed = session.Propose(intentId, "player", "token", "inventory.acquire", session.Revision, "inventory");
        var proposalEvent = journal.AppendProposal(proposed, "fsm-userio", DateTimeOffset.Parse("2026-12-08T01:00:00Z"));

        Assert.Equal(SceneSessionEventType.ProposalRecorded, proposalEvent.Type);
        Assert.Equal("player", proposalEvent.ActorId);
        Assert.Equal(intentId, proposalEvent.IntentId);
        Assert.Equal("PendingAdjudication", proposalEvent.Outcome);
        Assert.Equal("none", proposalEvent.DecisionAuthority);
        Assert.Equal(0, proposalEvent.ObservedRevision);
        Assert.Equal(0, proposalEvent.ResultingRevision);

        var decided = session.Adjudicate(intentId, true, "referee", "The token is within reach.");
        var decisionEvent = journal.AppendAdjudication(decided, "scene-host",
            DateTimeOffset.Parse("2026-12-08T01:00:01Z"), "human-referee");

        Assert.Equal(SceneSessionEventType.AdjudicationRecorded, decisionEvent.Type);
        Assert.Equal("player", decisionEvent.ActorId);
        Assert.Equal("referee", decisionEvent.AdjudicatorId);
        Assert.Equal(intentId, decisionEvent.IntentId);
        Assert.Equal("Committed", decisionEvent.Outcome);
        Assert.Equal("human-referee", decisionEvent.DecisionAuthority);
        Assert.Equal(0, decisionEvent.ObservedRevision);
        Assert.Equal(1, decisionEvent.ResultingRevision);
        Assert.Equal(2, journal.LastSequence);
    }

    [Fact]
    public void ResultAdaptersRejectTheWrongLifecycleStage()
    {
        var session = new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("room", "Room", "world", new HashSet<string> { "wait" }),
                new SceneEntity("inventory", "Inventory", "room", new HashSet<string>(), false)
            ],
            [new SceneActor("player", "inventory", new HashSet<string>())],
            [new SceneAction("wait", "")]);
        var journal = new SceneSessionEventJournal(session.SessionId);
        var pending = session.Propose(Guid.NewGuid(), "player", "room", "wait", 0);

        Assert.Throws<ArgumentException>(() => journal.AppendAdjudication(
            pending, "host", DateTimeOffset.UtcNow, "human-referee"));
        var decided = session.Adjudicate(pending.Intent.Id, false, "referee", "Not permitted.");
        Assert.Throws<ArgumentException>(() => journal.AppendProposal(
            decided, "host", DateTimeOffset.UtcNow));
        Assert.Empty(journal.Events);
    }

    [Fact]
    public void AppendAssignsStableSessionBindingAndMonotonicSequence()
    {
        var sessionId = Guid.NewGuid();
        var journal = new SceneSessionEventJournal(sessionId);
        var intentId = Guid.NewGuid();

        var proposed = journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "fsm-userio", "player",
            DateTimeOffset.Parse("2026-12-08T01:00:00Z"), 0, 0,
            intentId, "none", "pending"));
        var decided = journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.AdjudicationRecorded, "scene-host", "referee",
            DateTimeOffset.Parse("2026-12-08T01:00:03Z"), 0, 1,
            intentId, "human-referee", "committed", "The action was accepted."));

        Assert.Equal(sessionId, proposed.SessionId);
        Assert.Equal(1, proposed.Sequence);
        Assert.Equal(2, decided.Sequence);
        Assert.NotEqual(proposed.EventId, decided.EventId);
        Assert.Equal(2, journal.LastSequence);
        Assert.Equal(2, journal.Events.Count);
        Assert.Equal("human-referee", decided.DecisionAuthority);
        Assert.Null(proposed.AdjudicatorId);
    }

    [Fact]
    public void JsonRoundTripRestoresOrderedAppendOnlyHistory()
    {
        var journal = new SceneSessionEventJournal(Guid.NewGuid());
        journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "renderer", "player",
            DateTimeOffset.Parse("2026-12-08T01:00:00Z"), 3, 3,
            Guid.NewGuid(), "none", "pending"));
        journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.AdjudicationRecorded, "host", "gm",
            DateTimeOffset.Parse("2026-12-08T01:00:01Z"), 3, 4,
            journal.Events[0].IntentId, "human-referee", "committed"));

        var json = JsonSerializer.Serialize(journal.CaptureSnapshot());
        var snapshot = JsonSerializer.Deserialize<SceneSessionEventJournalSnapshot>(json);
        Assert.NotNull(snapshot);

        var restored = SceneSessionEventJournal.Restore(snapshot!);
        Assert.Equal(journal.SessionId, restored.SessionId);
        Assert.Equal(journal.Events, restored.Events);
        Assert.Equal(2, restored.LastSequence);
    }

    [Fact]
    public void RestoreRejectsGapsDuplicateIdsAndCrossSessionEvents()
    {
        var journal = new SceneSessionEventJournal(Guid.NewGuid());
        var first = journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "host", "player",
            DateTimeOffset.Parse("2026-12-08T01:00:00Z"), 0, 0,
            Guid.NewGuid(), "none", "pending"));
        var second = journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.AdjudicationRecorded, "host", "gm",
            DateTimeOffset.Parse("2026-12-08T01:00:01Z"), 0, 1,
            first.IntentId, "human-referee", "committed"));

        Assert.Throws<ArgumentException>(() => SceneSessionEventJournal.Restore(
            new SceneSessionEventJournalSnapshot(journal.SessionId, [first, second with { Sequence = 3 }])));
        Assert.Throws<ArgumentException>(() => SceneSessionEventJournal.Restore(
            new SceneSessionEventJournalSnapshot(journal.SessionId, [first, second with { EventId = first.EventId }])));
        Assert.Throws<ArgumentException>(() => SceneSessionEventJournal.Restore(
            new SceneSessionEventJournalSnapshot(journal.SessionId, [first with { SessionId = Guid.NewGuid() }])));
    }

    [Fact]
    public void AppendRequiresExplicitProvenanceAndUtcTimestamp()
    {
        var journal = new SceneSessionEventJournal(Guid.NewGuid());
        var intentId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "", "player",
            DateTimeOffset.UtcNow, 0, 0, intentId, "none", "pending")));
        Assert.Throws<ArgumentException>(() => journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "host", "player",
            DateTimeOffset.Parse("2026-12-08T01:00:00+02:00"), 0, 0, intentId, "none", "pending")));
        Assert.Throws<ArgumentException>(() => journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "host", "player",
            DateTimeOffset.UtcNow, 0, 0, intentId, "", "pending")));
        Assert.Empty(journal.Events);
    }
}
