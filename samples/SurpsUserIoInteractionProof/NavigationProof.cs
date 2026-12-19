using System.Text.Json;
using TheSingularityWorkshop.FSM_UserIO;
using TheSingularityWorkshop.SURPS.Core;

internal static class NavigationProof
{
    private const string PayloadSchema = "fsm-userio.first-person-navigation.v1";
    private const string Visitor = "shop-visitor";

    public static void Run(SceneSession session)
    {
        var initialRevision = session.Revision;
        var keyboard = FromKeyboard(session, "w", Guid.Parse("20000000-0000-0000-0000-000000000001"));
        var touch = FromTouch(session, 1d, 0d, Guid.Parse("20000000-0000-0000-0000-000000000002"));
        var look = FromPointer(session, 270d, -12d, Guid.Parse("20000000-0000-0000-0000-000000000003"));
        var released = FromTouch(session, 0d, 0d, Guid.Parse("20000000-0000-0000-0000-000000000004"));

        Require(keyboard.Intent.Name == "workshop.navigation.move", "Keyboard movement did not map to the source-neutral move intent.");
        Require(touch.Intent.Name == keyboard.Intent.Name, "Keyboard and touch movement did not converge on one intent.");
        Require(look.Intent.Name == "workshop.navigation.look", "Pointer look was not kept separate from movement.");

        var start = new PlayerState(0d, 0d, 0d, 0d);
        var moved = ApplyMove(start, keyboard, session);
        var looked = ApplyLook(moved, look, session);
        var afterRelease = ApplyMove(looked, released, session);
        Require(moved.Z < start.Z, "Forward movement did not move along the initial forward axis.");
        Require(looked.YawDegrees == -90d && looked.PitchDegrees == -12d, "Look did not preserve unrestricted yaw and bounded pitch.");
        Require(looked.X == moved.X && looked.Z == moved.Z, "Look unexpectedly changed player position.");
        Require(afterRelease == looked, "A released source continued to move the player.");

        var inspect = FromInspect(session, "sourcebook.shelf", Guid.Parse("20000000-0000-0000-0000-000000000005"));
        var accepted = InspectPolicy(inspect, session, withinRange: true);
        var rejected = InspectPolicy(inspect, session, withinRange: false);
        Require(accepted.Kind == FeedbackKind.Accepted && rejected.Kind == FeedbackKind.Rejected,
            "Inspection was not gated by the host's proximity policy.");

        try
        {
            _ = FromTouch(session, double.NaN, 0d, Guid.Parse("20000000-0000-0000-0000-000000000006"));
            throw new InvalidOperationException("Non-finite navigation input was not rejected.");
        }
        catch (ArgumentOutOfRangeException)
        {
            // Invalid values must not enter the semantic envelope.
        }

        var replayA = Replay(session, [keyboard, look]);
        var replayB = Replay(session, [keyboard, look]);
        Require(replayA == replayB, "Recorded navigation interactions did not replay deterministically.");
        Require(session.Revision == initialRevision, "Camera navigation or inspection mutated the SURPS roleplaying scene.");

        Console.WriteLine("Verified: keyboard and touch converge on workshop.navigation.move; pointer look is independent.");
        Console.WriteLine("Verified: host-bound participant/session context, source observations, correlation IDs, and typed payload schema.");
        Console.WriteLine("Verified: finite bounded payloads, source release, host-gated inspect, and deterministic navigation replay.");
        Console.WriteLine("Verified: navigation changes the host player snapshot, not the SURPS SceneSession revision.");
    }

    private static SemanticInteraction FromKeyboard(SceneSession session, string key, Guid correlationId)
    {
        var (forward, strafe) = key.ToLowerInvariant() switch
        {
            "w" or "arrowup" => (1d, 0d),
            "s" or "arrowdown" => (-1d, 0d),
            "a" or "arrowleft" => (0d, -1d),
            "d" or "arrowright" => (0d, 1d),
            _ => throw new ArgumentOutOfRangeException(nameof(key), "Unsupported navigation key.")
        };
        return Create(session, "keyboard", "keyboard.key-down", "move.axis", "workshop.navigation.move",
            new NavigationDelta(forward, strafe, 0d, 0d), correlationId);
    }

    private static SemanticInteraction FromTouch(SceneSession session, double forward, double strafe, Guid correlationId) =>
        Create(session, "touch", "touch.control-change", "move.axis", "workshop.navigation.move",
            new NavigationDelta(forward, strafe, 0d, 0d), correlationId);

    private static SemanticInteraction FromPointer(SceneSession session, double yawDelta, double pitchDelta, Guid correlationId) =>
        Create(session, "pointer", "pointer.relative-motion", "look.delta", "workshop.navigation.look",
            new NavigationDelta(0d, 0d, yawDelta, pitchDelta), correlationId);

    private static SemanticInteraction Create(
        SceneSession session,
        string source,
        string observationName,
        string expressionName,
        string intentName,
        NavigationDelta delta,
        Guid correlationId)
    {
        Validate(delta);
        return new SemanticInteraction(
            new SemanticIntent(intentName),
            new InteractionContext(correlationId, Visitor, session.SessionId),
            new SemanticObservation(observationName, DateTimeOffset.UnixEpoch, source, Confidence: 1d),
            new SemanticExpression(expressionName, DateTimeOffset.UnixEpoch, source),
            new SemanticPayload("application/json", PayloadSchema, JsonSerializer.SerializeToUtf8Bytes(delta)));
    }

    private static SemanticInteraction FromInspect(SceneSession session, string stationId, Guid correlationId) =>
        new(
            new SemanticIntent("workshop.navigation.inspect"),
            new InteractionContext(correlationId, Visitor, session.SessionId),
            new SemanticObservation("pointer-or-keyboard.activate", DateTimeOffset.UnixEpoch, "shop-browser-adapter", Confidence: 1d),
            new SemanticExpression("station.inspect", DateTimeOffset.UnixEpoch, "shop-browser-adapter"),
            new SemanticPayload("text/plain", "fsm-userio.station-reference.v1", System.Text.Encoding.UTF8.GetBytes(stationId)));

    private static PlayerState ApplyMove(PlayerState state, SemanticInteraction interaction, SceneSession session)
    {
        RequireHostContext(interaction, session);
        Require(interaction.Intent.Name == "workshop.navigation.move", "Expected a movement intent.");
        var delta = ReadNavigation(interaction);
        var radians = state.YawDegrees * Math.PI / 180d;
        var forwardX = Math.Sin(radians);
        var forwardZ = -Math.Cos(radians);
        var rightX = Math.Cos(radians);
        var rightZ = Math.Sin(radians);
        return state with
        {
            X = state.X + (forwardX * delta.Forward + rightX * delta.Strafe) * 0.35d,
            Z = state.Z + (forwardZ * delta.Forward + rightZ * delta.Strafe) * 0.35d
        };
    }

    private static PlayerState ApplyLook(PlayerState state, SemanticInteraction interaction, SceneSession session)
    {
        RequireHostContext(interaction, session);
        Require(interaction.Intent.Name == "workshop.navigation.look", "Expected a look intent.");
        var delta = ReadNavigation(interaction);
        return state with
        {
            YawDegrees = WrapDegrees(state.YawDegrees + delta.YawDegrees),
            PitchDegrees = Math.Clamp(state.PitchDegrees + delta.PitchDegrees, -80d, 80d)
        };
    }

    private static SemanticFeedback InspectPolicy(SemanticInteraction interaction, SceneSession session, bool withinRange)
    {
        RequireHostContext(interaction, session);
        var accepted = withinRange
            && interaction.Intent.Name == "workshop.navigation.inspect"
            && interaction.Payload?.MediaType == "text/plain"
            && interaction.Payload.Schema == "fsm-userio.station-reference.v1";
        return new SemanticFeedback(
            interaction.Context.CorrelationId,
            accepted ? FeedbackKind.Accepted : FeedbackKind.Rejected,
            accepted ? "Host accepted station inspection." : "Host rejected inspection; no operation was performed.");
    }

    private static PlayerState Replay(SceneSession session, IReadOnlyList<SemanticInteraction> interactions)
    {
        var state = new PlayerState(0d, 0d, 0d, 0d);
        foreach (var interaction in interactions)
        {
            state = interaction.Intent.Name switch
            {
                "workshop.navigation.move" => ApplyMove(state, interaction, session),
                "workshop.navigation.look" => ApplyLook(state, interaction, session),
                _ => throw new InvalidOperationException("Unsupported navigation intent.")
            };
        }
        return state;
    }

    private static NavigationDelta ReadNavigation(SemanticInteraction interaction)
    {
        if (interaction.Payload is null
            || interaction.Payload.MediaType != "application/json"
            || interaction.Payload.Schema != PayloadSchema)
            throw new InvalidOperationException("Host rejected an unknown navigation payload schema.");

        var delta = JsonSerializer.Deserialize<NavigationDelta>(interaction.Payload.Data.Span)
            ?? throw new InvalidOperationException("Navigation payload was empty.");
        Validate(delta);
        return delta;
    }

    private static void RequireHostContext(SemanticInteraction interaction, SceneSession session)
    {
        if (interaction.Context.SessionId != session.SessionId || interaction.Context.ParticipantId != Visitor)
            throw new InvalidOperationException("Host rejected an unknown participant or session.");
    }

    private static void Validate(NavigationDelta delta)
    {
        if (!double.IsFinite(delta.Forward) || !double.IsFinite(delta.Strafe)
            || !double.IsFinite(delta.YawDegrees) || !double.IsFinite(delta.PitchDegrees)
            || Math.Abs(delta.Forward) > 1d || Math.Abs(delta.Strafe) > 1d
            || Math.Abs(delta.YawDegrees) > 360d || Math.Abs(delta.PitchDegrees) > 180d)
            throw new ArgumentOutOfRangeException(nameof(delta), "Navigation values must be finite and within declared limits.");
    }

    private static double WrapDegrees(double value) => ((value + 180d) % 360d + 360d) % 360d - 180d;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed record NavigationDelta(double Forward, double Strafe, double YawDegrees, double PitchDegrees);
    private sealed record PlayerState(double X, double Z, double YawDegrees, double PitchDegrees);
}
