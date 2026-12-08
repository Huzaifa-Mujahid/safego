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
}
