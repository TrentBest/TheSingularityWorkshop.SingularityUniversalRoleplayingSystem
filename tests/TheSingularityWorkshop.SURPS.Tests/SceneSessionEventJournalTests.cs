using System.Text.Json;
using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class SceneSessionEventJournalTests
{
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
            DateTimeOffset.Now, 0, 0, intentId, "none", "pending")));
        Assert.Throws<ArgumentException>(() => journal.Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded, "host", "player",
            DateTimeOffset.UtcNow, 0, 0, intentId, "", "pending")));
        Assert.Empty(journal.Events);
    }
}
