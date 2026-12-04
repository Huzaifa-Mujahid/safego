using SafeGo.Api.Data;
using SafeGo.Core.Graph;
using SafeGo.Core.Routing;

namespace SafeGo.Tests;

public class RouteFinderTests
{
    // shared graph used by most tests (same as SampleGraph.Build())
    private static (RoadGraph Graph, RouteFinder Finder) BuildSampleGraph()
    {
        var g = SampleGraph.Build();
        var f = new RouteFinder(g);
        return (g, f);
    }

    [Fact]
    public void HomeToUni_Returns_HomeB_D_Uni_11Minutes()
    {
        // MUST PASS — canonical test from ARCHITECTURE.md section 12
        var (_, finder) = BuildSampleGraph();
        var result = finder.FindShortestPath("Home", "Uni");

        Assert.NotNull(result);
        Assert.Equal(new List<string> { "Home", "B", "D", "Uni" }, result.Path);
        Assert.Equal(11, result.TotalMinutes);
    }

    [Fact]
    public void HomeTo_C_Returns_9Minutes()
    {
        // Home -> A -> C = 4+5=9 (shorter than Home -> B -> C = 2+8=10)
        var (_, finder) = BuildSampleGraph();
        var result = finder.FindShortestPath("Home", "C");

        Assert.NotNull(result);
        Assert.Equal(9, result.TotalMinutes);
    }

    [Fact]
    public void HomeTo_Home_Returns_Home_0Minutes()
    {
        var (_, finder) = BuildSampleGraph();
        var result = finder.FindShortestPath("Home", "Home");

        Assert.NotNull(result);
        Assert.Equal(new List<string> { "Home" }, result.Path);
        Assert.Equal(0, result.TotalMinutes);
    }

    [Fact]
    public void HomeTo_Island_ReturnsNull()
    {
        // Island is in the graph but unreachable from Home
        var (_, finder) = BuildSampleGraph();
        var result = finder.FindShortestPath("Home", "Island");

        Assert.Null(result);
    }

    [Fact]
    public void UnknownDestination_ReturnsNull()
    {
        var (_, finder) = BuildSampleGraph();
        var result = finder.FindShortestPath("Home", "Mars");

        Assert.Null(result);
    }

    [Fact]
    public void UnknownStart_ThrowsArgumentException()
    {
        var (_, finder) = BuildSampleGraph();
        Assert.Throws<ArgumentException>(() => finder.FindShortestPath("Mars", "Uni"));
    }
}
