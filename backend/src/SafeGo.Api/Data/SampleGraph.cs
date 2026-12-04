using SafeGo.Core.Graph;

namespace SafeGo.Api.Data;

/// <summary>
/// Builds the fixed road network used in development and tests.
/// "Island" is in the graph but has no roads (unreachable from any other place).
/// Do NOT expose "Island" in GET /api/places.
/// </summary>
public static class SampleGraph
{
    /// <summary>
    /// Constructs and returns the pre-configured <see cref="RoadGraph"/>.
    /// Roads (minutes): Home-A 4, Home-B 2, B-D 3, B-C 8, A-C 5, D-Uni 6, C-Uni 3.
    /// Shortest path Home -> Uni = Home-B-D-Uni = 11 minutes.
    /// </summary>
    public static RoadGraph Build()
    {
        var g = new RoadGraph();

        g.AddRoad("Home", "A",   4);
        g.AddRoad("Home", "B",   2);
        g.AddRoad("B",    "D",   3);
        g.AddRoad("B",    "C",   8);
        g.AddRoad("A",    "C",   5);
        g.AddRoad("D",    "Uni", 6);
        g.AddRoad("C",    "Uni", 3);

        // isolated place for testing the unreachable case
        g.AddPlace("Island");

        return g;
    }

    /// <summary>
    /// The ordered list of places shown to the user.
    /// "Island" is intentionally excluded.
    /// </summary>
    public static readonly IReadOnlyList<string> PublicPlaces =
        new[] { "Home", "A", "B", "C", "D", "Uni" };
}
