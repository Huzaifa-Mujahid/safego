namespace SafeGo.Core.Models;

/// <summary>
/// Processing priority: lower number = handled first (1 is the most urgent).
/// </summary>
public enum EventPriority
{
    Sos = 1,
    SafetyCheck = 2,
    Normal = 3,
}

/// <summary>Maps an event type to its priority.</summary>
public static class EventPriorityMap
{
    /// <summary>
    /// SOS -> 1. SAFETY_CHECK and DEVIATION -> 2. Everything else -> 3.
    /// Time: O(1).
    /// </summary>
    /// <exception cref="ArgumentException">The event type is not supported.</exception>
    public static EventPriority FromEventType(string? eventType) => EventTypes.Normalize(eventType) switch
    {
        EventTypes.Sos => EventPriority.Sos,
        EventTypes.SafetyCheck or EventTypes.Deviation => EventPriority.SafetyCheck,
        EventTypes.Started
            or EventTypes.LocationUpdate
            or EventTypes.ImSafe
            or EventTypes.Arrived => EventPriority.Normal,
        _ => throw new ArgumentException(
            $"Unknown event type '{eventType}'.", nameof(eventType)),
    };
}
