using SafeGo.Core.Graph;

namespace SafeGo.Core.Routing;

/// <summary>
/// Finds shortest paths on a <see cref="RoadGraph"/> using Dijkstra's algorithm.
/// Time complexity: O((V + E) log V) — each vertex is processed once and each
/// edge relaxation pushes at most one entry onto the min-heap.
/// </summary>
public class RouteFinder
{
    private readonly RoadGraph _graph;

    /// <summary>Creates a RouteFinder bound to the given graph.</summary>
    public RouteFinder(RoadGraph graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Runs Dijkstra from <paramref name="start"/> and returns the distance
    /// and predecessor maps for every reachable place.
    /// Time: O((V + E) log V).
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if <paramref name="start"/> is not in the graph.</exception>
    public (Dictionary<string, int> Dist, Dictionary<string, string> Prev) Dijkstra(string start)
    {
        if (!_graph.HasPlace(start))
            throw new ArgumentException($"Start place '{start}' is not in the graph.", nameof(start));

        var dist = new Dictionary<string, int>();
        var prev = new Dictionary<string, string>();

        // initialise all distances to infinity
        foreach (var place in _graph.Places())
            dist[place] = int.MaxValue;

        dist[start] = 0;

        // min-heap: (place, tentative distance)
        var heap = new PriorityQueue<string, int>();
        heap.Enqueue(start, 0);

        while (heap.Count > 0)
        {
            heap.TryDequeue(out var u, out var d);

            // skip stale entries (no decrease-key in C# PriorityQueue)
            // u is never null here because we checked heap.Count > 0 above
            if (d > dist[u!])
                continue;

            foreach (var (neighbour, weight) in _graph.GetNeighbours(u!))
            {
                // safe addition: dist[u] is not MaxValue here
                int alt = dist[u!] + weight;
                if (alt < dist[neighbour])
                {
                    dist[neighbour] = alt;
                    prev[neighbour] = u;
                    heap.Enqueue(neighbour, alt); // push new (improved) entry
                }
            }
        }

        return (dist, prev);
    }

    /// <summary>
    /// Finds the shortest path from <paramref name="start"/> to <paramref name="end"/>.
    /// Returns <c>null</c> when the destination is unknown or unreachable.
    /// Time: O((V + E) log V) for the Dijkstra pass, then O(V) to rebuild path.
    /// </summary>
    public RouteResult? FindShortestPath(string start, string end)
    {
        // unknown destination — null, never throws
        if (!_graph.HasPlace(end))
            return null;

        var (dist, prev) = Dijkstra(start); // may throw if start unknown

        // unreachable
        if (dist[end] == int.MaxValue)
            return null;

        // same place
        if (start == end)
            return new RouteResult(new List<string> { start }, 0);

        // rebuild path by walking backwards through predecessors
        var path = new List<string>();
        string current = end;
        while (current != start)
        {
            path.Add(current);
            current = prev[current];
        }
        path.Add(start);
        path.Reverse();

        return new RouteResult(path, dist[end]);
    }
}
