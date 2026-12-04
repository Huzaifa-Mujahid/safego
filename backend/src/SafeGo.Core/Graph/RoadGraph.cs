namespace SafeGo.Core.Graph;

/// <summary>
/// Weighted undirected graph backed by an adjacency-list dictionary.
/// Space: O(V + E).
/// </summary>
public class RoadGraph
{
    // adjacency list: place -> list of (neighbour, weight in minutes)
    private readonly Dictionary<string, List<(string Neighbour, int Minutes)>> _adj = new();

    /// <summary>
    /// Adds a bidirectional road between <paramref name="a"/> and <paramref name="b"/>.
    /// Time: O(1) amortised.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when <paramref name="minutes"/> is negative.</exception>
    public void AddRoad(string a, string b, int minutes)
    {
        if (minutes < 0)
            throw new ArgumentException($"Road weight cannot be negative (got {minutes}).", nameof(minutes));

        // ensure both nodes exist in the map even if they have no other roads
        EnsureNode(a);
        EnsureNode(b);

        _adj[a].Add((b, minutes));
        _adj[b].Add((a, minutes));
    }

    /// <summary>
    /// Adds a place with no roads. Useful for isolated nodes (e.g. "Island").
    /// Time: O(1).
    /// </summary>
    public void AddPlace(string place) => EnsureNode(place);

    /// <summary>
    /// Returns all neighbours of <paramref name="place"/>.
    /// Returns an empty list when the place is not in the graph.
    /// Time: O(1) average.
    /// </summary>
    public IReadOnlyList<(string Neighbour, int Minutes)> GetNeighbours(string place)
    {
        return _adj.TryGetValue(place, out var list)
            ? list.AsReadOnly()
            : Array.Empty<(string, int)>();
    }

    /// <summary>Returns true if <paramref name="place"/> exists in the graph. O(1) average.</summary>
    public bool HasPlace(string place) => _adj.ContainsKey(place);

    /// <summary>Returns all place names in the graph.</summary>
    public IEnumerable<string> Places() => _adj.Keys;

    // private helper — create the node entry if it does not exist yet
    private void EnsureNode(string place)
    {
        if (!_adj.ContainsKey(place))
            _adj[place] = new List<(string, int)>();
    }
}
