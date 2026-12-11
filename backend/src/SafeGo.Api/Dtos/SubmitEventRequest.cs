using System.ComponentModel.DataAnnotations;

namespace SafeGo.Api.Dtos;

/// <summary>Body of POST /api/journeys/{id}/events.</summary>
public class SubmitEventRequest
{
    /// <summary>STARTED, LOCATION_UPDATE, IM_SAFE, SAFETY_CHECK, DEVIATION, SOS or ARRIVED.</summary>
    [Required(ErrorMessage = "eventType is required.")]
    public string EventType { get; set; } = string.Empty;

    /// <summary>Optional place on the route.</summary>
    public string? Place { get; set; }

    /// <summary>Optional free-text note.</summary>
    public string? Note { get; set; }

    /// <summary>Optional GPS latitude of the device when the event happened.</summary>
    [Range(-90, 90, ErrorMessage = "latitude must be between -90 and 90.")]
    public double? Latitude { get; set; }

    /// <summary>Optional GPS longitude of the device when the event happened.</summary>
    [Range(-180, 180, ErrorMessage = "longitude must be between -180 and 180.")]
    public double? Longitude { get; set; }
}
