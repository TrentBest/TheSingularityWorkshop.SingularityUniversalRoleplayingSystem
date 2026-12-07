using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class HostedMapGraphTests
{
    [Fact]
    public void ParentProjectionReferencesNestedMapWithoutFlatteningItsDetails()
    {
        var childFeatures = new[]
        {
            new SurpsMapFeature("room.entry", "location", "A detailed chamber"),
            new SurpsMapFeature("npc.guard", "character", "Guard with authored state")
        };
        var graph = new HostedMapGraph(
            [
                new SurpsMapDefinition("campaign.world", "Campaign World", "world", []),
                new SurpsMapDefinition("dungeon.level-1", "Dungeon Level One", "dungeon-local", childFeatures)
            ],
            [
                new HostedMapLink("world.dungeon-portal", "campaign.world", "dungeon.level-1",
                    "Ancient Entrance", new MapSurfacePlacement(420, 180, 96, 72, 12, 3))
            ]);

        var parentView = Assert.Single(graph.GetHostedMaps("campaign.world"));
        Assert.Equal("dungeon.level-1", parentView.ChildMapId);
        Assert.Equal("Ancient Entrance", parentView.DisplayLabel);
        Assert.Equal(420, parentView.Placement.X);
        Assert.Equal("Dungeon Level One", parentView.ChildName);

        var nestedMap = graph.GetMap(parentView.ChildMapId);
        Assert.Equal("dungeon-local", nestedMap.CoordinateSpace);
        Assert.Equal(2, nestedMap.Features.Count);
        Assert.Equal("A detailed chamber", nestedMap.Features[0].Data);
        Assert.Empty(graph.GetHostedMaps("dungeon.level-1"));
    }

    [Fact]
    public void NestedMapGraphRejectsCyclesAndUnknownReferences()
    {
        var maps = new[]
        {
            new SurpsMapDefinition("a", "A", "local-a", []),
            new SurpsMapDefinition("b", "B", "local-b", [])
        };
        Assert.Throws<ArgumentException>(() => new HostedMapGraph(maps,
        [
            new HostedMapLink("a-b", "a", "b", "B", new MapSurfacePlacement(0, 0, 10, 10)),
            new HostedMapLink("b-a", "b", "a", "A", new MapSurfacePlacement(0, 0, 10, 10))
        ]));
        Assert.Throws<ArgumentException>(() => new HostedMapGraph(maps,
        [
            new HostedMapLink("missing", "a", "not-present", "Missing", new MapSurfacePlacement(0, 0, 10, 10))
        ]));
    }

    [Fact]
    public void HostedMapPlacementMustBeFiniteAndHavePositiveArea()
    {
        var map = new[] { new SurpsMapDefinition("world", "World", "world", []) };
        Assert.Throws<ArgumentException>(() => new HostedMapGraph(map,
        [
            new HostedMapLink("bad", "world", "world", "Bad", new MapSurfacePlacement(0, 0, 0, 10))
        ]));
    }
}
