namespace TheSingularityWorkshop.SURPS.Core;

/// <summary>Semantic category for an append-only scene-session trace entry.</summary>
public enum SceneSessionEventType
{
    ProposalRecorded,
    AdjudicationRecorded
}

/// <summary>
/// Caller-supplied provenance for a scene event. Identity, sequence, and session binding
/// are assigned and validated by <see cref="SceneSessionEventJournal"/>.
/// </summary>
public sealed record SceneSessionEventDraft(
    SceneSessionEventType Type,
    string Source,
    string ActorId,
    DateTimeOffset OccurredAtUtc,
    long ObservedRevision,
    long ResultingRevision,
    Guid IntentId,
    string DecisionAuthority,
    string Outcome,
    string? Reason = null,
    string? AdjudicatorId = null);

/// <summary>A stable, ordered, provenance-bearing scene-session event.</summary>
public sealed record SceneSessionEvent(
    Guid EventId,
    Guid SessionId,
    long Sequence,
    SceneSessionEventType Type,
    string Source,
    string ActorId,
    DateTimeOffset OccurredAtUtc,
    long ObservedRevision,
    long ResultingRevision,
    Guid IntentId,
    string DecisionAuthority,
    string Outcome,
    string? Reason,
    string? AdjudicatorId = null);

/// <summary>Portable snapshot of an in-memory event journal.</summary>
public sealed record SceneSessionEventJournalSnapshot(
    Guid SessionId,
    IReadOnlyList<SceneSessionEvent> Events);

/// <summary>
/// Append-only semantic event journal for a scene session. It provides ordering and
/// provenance validation, but deliberately does not provide durable storage, authentication,
/// concurrency control, or transactional coupling to SceneSession mutations.
/// </summary>
public sealed class SceneSessionEventJournal
{
    private readonly List<SceneSessionEvent> _events = [];
    private readonly HashSet<Guid> _eventIds = [];

    public SceneSessionEventJournal(Guid sessionId)
    {
        if (sessionId == Guid.Empty)
            throw new ArgumentException("Session identity must be non-empty.", nameof(sessionId));
        SessionId = sessionId;
    }

    public Guid SessionId { get; }
    public long LastSequence => _events.Count == 0 ? 0 : _events[^1].Sequence;
    public IReadOnlyList<SceneSessionEvent> Events => _events.ToArray();

    /// <summary>Appends a validated result returned by <see cref="SceneSession.Propose"/>.</summary>
    public SceneSessionEvent AppendProposal(IntentResult result, string source, DateTimeOffset occurredAtUtc)
    {
        ArgumentNullException.ThrowIfNull(result);
        var intent = result.Intent ?? throw new ArgumentException("Intent result must contain an intent.", nameof(result));
        if (intent.Status is not (IntentStatus.PendingAdjudication or IntentStatus.Rejected or IntentStatus.Stale) || intent.AdjudicatorId is not null)
            throw new ArgumentException("A proposal event must describe an undecided pending, rejected, or stale proposal.", nameof(result));

        return Append(new SceneSessionEventDraft(
            SceneSessionEventType.ProposalRecorded,
            source,
            intent.ActorId,
            occurredAtUtc,
            intent.ExpectedRevision,
            result.CurrentRevision,
            intent.Id,
            "none",
            intent.Status.ToString(),
            intent.DecisionReason));
    }

    /// <summary>Appends a validated result returned by <see cref="SceneSession.Adjudicate"/>.</summary>
    /// <remarks>
    /// The caller supplies the asserted decision authority. This records provenance; it does
    /// not authenticate the adjudicator or prove that the authority is genuine.
    /// </remarks>
    public SceneSessionEvent AppendAdjudication(
        IntentResult result,
        string source,
        DateTimeOffset occurredAtUtc,
        string decisionAuthority)
    {
        ArgumentNullException.ThrowIfNull(result);
        var intent = result.Intent ?? throw new ArgumentException("Intent result must contain an intent.", nameof(result));
        if (intent.Status is not (IntentStatus.Committed or IntentStatus.Rejected or IntentStatus.Stale))
            throw new ArgumentException("An adjudication event must describe a decided, rejected, or stale intent.", nameof(result));
        if (string.IsNullOrWhiteSpace(intent.AdjudicatorId))
            throw new ArgumentException("An adjudicated intent must identify its adjudicator.", nameof(result));

        return Append(new SceneSessionEventDraft(
            SceneSessionEventType.AdjudicationRecorded,
            source,
            intent.ActorId,
            occurredAtUtc,
            intent.ExpectedRevision,
            result.CurrentRevision,
            intent.Id,
            decisionAuthority,
            intent.Status.ToString(),
            intent.DecisionReason,
            intent.AdjudicatorId));
    }

    /// <summary>Appends one event, assigning its stable identity and next sequence.</summary>
    public SceneSessionEvent Append(SceneSessionEventDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ValidateDraft(draft);
        var entry = new SceneSessionEvent(
            Guid.NewGuid(), SessionId, LastSequence + 1, draft.Type, draft.Source,
            draft.ActorId, draft.OccurredAtUtc, draft.ObservedRevision,
            draft.ResultingRevision, draft.IntentId, draft.DecisionAuthority,
            draft.Outcome, draft.Reason, draft.AdjudicatorId);
        _eventIds.Add(entry.EventId);
        _events.Add(entry);
        return entry;
    }

    public SceneSessionEventJournalSnapshot CaptureSnapshot() =>
        new(SessionId, _events.ToArray());

    /// <summary>Restores a journal only when its identity, ordering, and entries validate.</summary>
    public static SceneSessionEventJournal Restore(SceneSessionEventJournalSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.SessionId == Guid.Empty)
            throw new ArgumentException("Snapshot session identity must be non-empty.", nameof(snapshot));
        ArgumentNullException.ThrowIfNull(snapshot.Events);

        var journal = new SceneSessionEventJournal(snapshot.SessionId);
        long expectedSequence = 1;
        foreach (var entry in snapshot.Events)
        {
            if (entry is null)
                throw new ArgumentException("Snapshot cannot contain a null event.", nameof(snapshot));
            if (entry.EventId == Guid.Empty || !journal._eventIds.Add(entry.EventId))
                throw new ArgumentException("Snapshot event identities must be non-empty and unique.", nameof(snapshot));
            if (entry.SessionId != snapshot.SessionId || entry.Sequence != expectedSequence)
                throw new ArgumentException("Snapshot events must belong to the journal session and have contiguous sequence numbers.", nameof(snapshot));
            ValidateDraft(new SceneSessionEventDraft(
                entry.Type, entry.Source, entry.ActorId, entry.OccurredAtUtc,
                entry.ObservedRevision, entry.ResultingRevision, entry.IntentId,
                entry.DecisionAuthority, entry.Outcome, entry.Reason, entry.AdjudicatorId));
            journal._events.Add(entry);
            expectedSequence++;
        }
        return journal;
    }

    private static void ValidateDraft(SceneSessionEventDraft draft)
    {
        if (!Enum.IsDefined(draft.Type))
            throw new ArgumentException("Event type is not recognized.", nameof(draft));
        if (string.IsNullOrWhiteSpace(draft.Source))
            throw new ArgumentException("Event source is required.", nameof(draft));
        if (string.IsNullOrWhiteSpace(draft.ActorId))
            throw new ArgumentException("Event actor identity is required.", nameof(draft));
        if (draft.OccurredAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Event timestamp must be normalized to UTC.", nameof(draft));
        if (draft.ObservedRevision < 0 || draft.ResultingRevision < 0)
            throw new ArgumentOutOfRangeException(nameof(draft), "Event revisions cannot be negative.");
        if (draft.IntentId == Guid.Empty)
            throw new ArgumentException("Intent identity is required.", nameof(draft));
        if (string.IsNullOrWhiteSpace(draft.DecisionAuthority))
            throw new ArgumentException("Decision authority must be explicit; use 'none' when no decision was made.", nameof(draft));
        if (string.IsNullOrWhiteSpace(draft.Outcome))
            throw new ArgumentException("Event outcome is required.", nameof(draft));
        if (draft.Type == SceneSessionEventType.ProposalRecorded && draft.AdjudicatorId is not null)
            throw new ArgumentException("A proposal event cannot identify an adjudicator.", nameof(draft));
        if (draft.AdjudicatorId is not null && string.IsNullOrWhiteSpace(draft.AdjudicatorId))
            throw new ArgumentException("Adjudicator identity cannot be blank.", nameof(draft));
    }
}
