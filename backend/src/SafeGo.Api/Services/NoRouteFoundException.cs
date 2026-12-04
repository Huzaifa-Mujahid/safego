namespace SafeGo.Api.Services;

/// <summary>
/// Thrown when the graph cannot find a path between start and destination.
/// Maps to HTTP 404 in the controller.
/// </summary>
public class NoRouteFoundException : Exception
{
    public NoRouteFoundException(string start, string destination)
        : base($"No route found from '{start}' to '{destination}'.")
    {
    }
}
