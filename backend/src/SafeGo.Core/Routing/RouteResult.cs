namespace SafeGo.Core.Routing;

/// <summary>
/// Holds the result of a shortest-path search.
/// </summary>
/// <param name="Path">Ordered list of places from start to end.</param>
/// <param name="TotalMinutes">Sum of edge weights along the path.</param>
public record RouteResult(List<string> Path, int TotalMinutes);
