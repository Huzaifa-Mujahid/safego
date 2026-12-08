namespace SafeGo.Core.Models;

/// <summary>
/// The event types the API accepts. Values match the database check constraint
/// in database/schema.sql.
/// </summary>
public static class EventTypes
{
    public const string Started = "STARTED";
    public const string LocationUpdate = "LOCATION_UPDATE";
    public const string ImSafe = "IM_SAFE";
    public const string SafetyCheck = "SAFETY_CHECK";
    public const string Deviation = "DEVIATION";
    public const string Sos = "SOS";
    public const string Arrived = "ARRIVED";

    /// <summary>Every accepted event type.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        Started,
        LocationUpdate,
        ImSafe,
        SafetyCheck,
        Deviation,
        Sos,
        Arrived,
    };

    /// <summary>Trims and upper-cases a value so " sos " becomes "SOS".</summary>
    public static string Normalize(string? eventType)
        => (eventType ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>True when the (already normalized) value is an accepted event type.</summary>
    public static bool IsValid(string? eventType)
        => All.Contains(Normalize(eventType));
}
