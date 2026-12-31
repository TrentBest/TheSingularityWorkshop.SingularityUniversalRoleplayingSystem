using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class WalkableShopRuntimeSceneArtifactTests
{
    private const string SourceRevision = "surps-source-123";

    private static readonly byte[] Catalogue = Encoding.UTF8.GetBytes("""
        {"schemaVersion":1,"books":[{"id":"core"},{"id":"dungeons"}]}
        """);

    private static SceneSession CreateSession(long revision = 4)
    {
        var actions = new[]
        {
            new SceneAction("inspect", "", false),
            new SceneAction("take", "shop.take", false, SceneActionEffect.TakeIntoInventory)
        };
        return new SceneSession(
            [
                new SceneEntity("world", "World", "world", new HashSet<string>(), false),
                new SceneEntity("inventory", "Inventory", "world", new HashSet<string>(), false),
                new SceneEntity("display.core", "Core display", "world", new HashSet<string> { "inspect", "take" }),
                new SceneEntity("display.dungeons", "Dungeons display", "world", new HashSet<string> { "inspect", "take" })
            ],
            [new SceneActor("visitor", "inventory", new HashSet<string> { "shop.take" })],
            actions,
            initialRevision: revision,
            sessionId: Guid.Parse("f125d27d-7fb5-4b35-9b9c-f8a8d5e1b123"));
    }

    private static byte[] CreateLayout(byte[]? catalogue = null, string sourceRevision = SourceRevision)
    {
        var digest = Convert.ToHexStringLower(SHA256.HashData(catalogue ?? Catalogue));
        var layout = new
        {
            schema = "surps.walkable-shop-layout.v1",
            sourceRevision,
            catalogueSha256 = digest,
            coordinateFrame = "surps.shop-floor",
            units = "metres",
            placementPolicy = "test-fixture-v1",
            instances = new[]
            {
                new { sceneEntityId = "display.core", bookId = "core", wallSide = "left", facing = "east",
                    position = new { x = 0f, y = 1f, z = 0f },
                    bounds = new { minX = -1f, maxX = 1f, minY = 0f, maxY = 2f, minZ = -1f, maxZ = 1f },
                    affordances = new[] { "inspect", "take" }, coverAssetPath = (string?)null },
                new { sceneEntityId = "display.dungeons", bookId = "dungeons", wallSide = "right", facing = "west",
                    position = new { x = 2f, y = 1f, z = 0f },
                    bounds = new { minX = 1f, maxX = 3f, minY = 0f, maxY = 2f, minZ = -1f, maxZ = 1f },
                    affordances = new[] { "inspect", "take" }, coverAssetPath = (string?)null }
            }
        };
        return JsonSerializer.SerializeToUtf8Bytes(layout);
    }

    [Fact]
    public void CreateBindsExactSessionRevisionProjectionAndCatalogueLayout()
    {
        var session = CreateSession();
        var artifact = WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", Catalogue, CreateLayout(), SourceRevision);

        Assert.Equal(session.CaptureSnapshot().SessionId, artifact.SessionId);
        Assert.Equal(4, artifact.SessionRevision);
        Assert.Equal("visitor", artifact.ObserverId);
        Assert.Equal(SourceRevision, artifact.SourceRevision);
        Assert.Equal(2, artifact.Instances.Count);
        Assert.True(artifact.IsCurrent(session, "visitor", Catalogue));
    }

    [Fact]
    public void ArtifactCollectionsCannotBeMutatedThroughExposedInterfaces()
    {
        var artifact = WalkableShopRuntimeSceneArtifact.Create(
            CreateSession(), "visitor", Catalogue, CreateLayout(), SourceRevision);

        var instances = Assert.IsAssignableFrom<System.Collections.Generic.IList<WalkableShopDisplayInstance>>(
            artifact.Instances);
        Assert.True(instances.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => instances[0] = artifact.Instances[1]);

        var affordances = Assert.IsAssignableFrom<System.Collections.Generic.IList<string>>(
            artifact.Instances[0].Affordances);
        Assert.True(affordances.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => affordances[0] = "open");
        Assert.Equal(new[] { "inspect", "take" }, artifact.Instances[0].Affordances);
    }

    [Fact]
    public void IsCurrentRejectsChangedSessionRevisionObserverAndCatalogue()
    {
        var session = CreateSession();
        var artifact = WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", Catalogue, CreateLayout(), SourceRevision);
        var changed = session.Propose(Guid.NewGuid(), "visitor", "display.core", "inspect", 4).Intent;
        session.Adjudicate(changed.Id, true, "referee", "Inspection accepted.");

        Assert.False(artifact.IsCurrent(session, "visitor", Catalogue));
        Assert.False(artifact.IsCurrent(CreateSession(), "other-visitor", Catalogue));
        Assert.False(artifact.IsCurrent(CreateSession(), "visitor", Encoding.UTF8.GetBytes(
            """{"schemaVersion":1,"books":[{"id":"core"},{"id":"changed"}]}""")));
    }

    [Fact]
    public void CreateRejectsSourceRevisionCatalogueDigestAndIncompleteAffordanceMismatch()
    {
        var session = CreateSession();
        Assert.Throws<InvalidOperationException>(() => WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", Catalogue, CreateLayout(sourceRevision: "other"), SourceRevision));

        var changedCatalogue = Encoding.UTF8.GetBytes(
            """{"schemaVersion":1,"books":[{"id":"core"},{"id":"changed"}]}""");
        Assert.Throws<InvalidOperationException>(() => WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", changedCatalogue, CreateLayout(), SourceRevision));

        var root = JsonNode.Parse(CreateLayout())!.AsObject();
        root["instances"]![0]!["affordances"] = new JsonArray(JsonValue.Create("inspect"));
        Assert.Throws<InvalidOperationException>(() => WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", Catalogue, JsonSerializer.SerializeToUtf8Bytes(root), SourceRevision));

        var unauthorized = JsonNode.Parse(CreateLayout())!.AsObject();
        unauthorized["instances"]![0]!["affordances"] =
            new JsonArray(JsonValue.Create("inspect"), JsonValue.Create("take"), JsonValue.Create("open"));
        Assert.Throws<InvalidOperationException>(() => WalkableShopRuntimeSceneArtifact.Create(
            session, "visitor", Catalogue, JsonSerializer.SerializeToUtf8Bytes(unauthorized), SourceRevision));
    }
}
