using SafeGo.Core.Graph;

namespace SafeGo.Tests;

public class RoadGraphTests
{
    private static RoadGraph BuildSimple()
    {
        var g = new RoadGraph();
        g.AddRoad("Home", "A", 4);
        g.AddRoad("Home", "B", 2);
        return g;
    }

    [Fact]
    public void AddRoad_StoresBothDirections()
    {
        var g = BuildSimple();

        // Home -> A should appear in Home's neighbours
        var fromHome = g.GetNeighbours("Home");
        Assert.Contains(fromHome, n => n.Neighbour == "A" && n.Minutes == 4);
        Assert.Contains(fromHome, n => n.Neighbour == "B" && n.Minutes == 2);

        // A -> Home should appear in A's neighbours (undirected)
        var fromA = g.GetNeighbours("A");
        Assert.Contains(fromA, n => n.Neighbour == "Home" && n.Minutes == 4);
    }

    [Fact]
    public void AddRoad_NegativeWeight_ThrowsArgumentException()
    {
        var g = new RoadGraph();
        Assert.Throws<ArgumentException>(() => g.AddRoad("X", "Y", -1));
    }

    [Fact]
    public void GetNeighbours_UnknownPlace_ReturnsEmptyList()
    {
        var g = BuildSimple();
        var neighbours = g.GetNeighbours("NonExistent");
        Assert.Empty(neighbours);
    }

    [Fact]
    public void HasPlace_KnownPlace_ReturnsTrue()
    {
        var g = BuildSimple();
        Assert.True(g.HasPlace("Home"));
        Assert.True(g.HasPlace("A"));
    }

    [Fact]
    public void HasPlace_UnknownPlace_ReturnsFalse()
    {
        var g = BuildSimple();
        Assert.False(g.HasPlace("Mars"));
    }

    [Fact]
    public void Places_ReturnsAllNodes()
    {
        var g = BuildSimple();
        var places = g.Places().ToHashSet();
        Assert.Contains("Home", places);
        Assert.Contains("A", places);
        Assert.Contains("B", places);
    }
}
