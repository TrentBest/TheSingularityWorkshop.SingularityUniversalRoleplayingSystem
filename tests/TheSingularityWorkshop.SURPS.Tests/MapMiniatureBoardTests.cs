using TheSingularityWorkshop.SURPS.Core;
using Xunit;

namespace TheSingularityWorkshop.SURPS.Tests;

public sealed class MapMiniatureBoardTests
{
    private static HostedMapGraph CreateMaps() => new(
        [
            new SurpsMapDefinition("campaign", "Campaign", "campaign-grid",
                [new SurpsMapFeature("portal", "hosted-map", "dungeon")]),
            new SurpsMapDefinition("dungeon", "Dungeon", "dungeon-grid",
                [new SurpsMapFeature("room", "room", "stone chamber")])
        ],
        [new HostedMapLink("dungeon-portal", "campaign", "dungeon", "Enter dungeon",
            new MapSurfacePlacement(10, 20, 5, 5))]);

    private static MiniatureCatalog CreateCatalog() => new(
        [
            new MiniatureType("hero", "Adventurer", "Characters"),
            new MiniatureType("goblin", "Goblin", "Creatures"),
            new MiniatureType("dragon", "Dragon", "Creatures")
        ]);

    [Fact]
    public void BinsSelectStableInstancesAndPlaceThemOnIndependentMaps()
    {
        var catalog = CreateCatalog();
        Assert.Equal(["Dragon", "Goblin"], catalog.GetBin("Creatures").Select(x => x.Name));
        Assert.Equal(["Characters", "Creatures"], catalog.Categories);

        var board = new MapMiniatureBoard(CreateMaps(), catalog);
        var selection = catalog.Select("goblin");
        var instance = board.Instantiate("goblin-01", selection);
        Assert.Equal("goblin", instance.MiniatureTypeId);

        var first = board.Place(instance.Id, "campaign", 4.5, 7.25, 90, 2);
        Assert.Equal("campaign", first.MapId);
        Assert.Equal(first, Assert.Single(board.GetPlacements("campaign")));
        Assert.Empty(board.GetPlacements("dungeon"));

        var moved = board.Move(instance.Id, "dungeon", 2, 3, 180, 1);
        Assert.Equal("dungeon", moved.MapId);
        Assert.Empty(board.GetPlacements("campaign"));
        Assert.Equal(moved, Assert.Single(board.GetPlacements("dungeon")));
        Assert.Equal("goblin-01", Assert.Single(board.Instances).Id);
    }

    [Fact]
    public void PlacementRejectsUnknownInstancesMapsAndNonFiniteCoordinates()
    {
        var board = new MapMiniatureBoard(CreateMaps(), CreateCatalog());
        Assert.Throws<KeyNotFoundException>(() => board.Place("missing", "campaign", 0, 0));
        var instance = board.Instantiate("hero-01", board is not null ? CreateCatalog().Select("hero") : null!);
        Assert.Throws<KeyNotFoundException>(() => board.Place(instance.Id, "missing-map", 0, 0));
        Assert.Throws<ArgumentException>(() => board.Place(instance.Id, "campaign", double.NaN, 0));
        board.Place(instance.Id, "campaign", 0, 0);
        Assert.Throws<InvalidOperationException>(() => board.Place(instance.Id, "campaign", 1, 1));
        Assert.Throws<KeyNotFoundException>(() => board.Move("unplaced", "campaign", 0, 0));
        Assert.True(board.Remove(instance.Id));
        Assert.Empty(board.GetPlacements("campaign"));
    }
}
