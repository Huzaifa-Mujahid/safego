using System.ComponentModel.DataAnnotations;

namespace SafeGo.Api.Dtos;

/// <summary>Request body for POST /api/journeys.</summary>
public class StartJourneyRequest
{
    [Required(ErrorMessage = "userId is required.")]
    [MinLength(1, ErrorMessage = "userId cannot be empty.")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "start is required.")]
    [MinLength(1, ErrorMessage = "start cannot be empty.")]
    public string Start { get; set; } = string.Empty;

    [Required(ErrorMessage = "destination is required.")]
    [MinLength(1, ErrorMessage = "destination cannot be empty.")]
    public string Destination { get; set; } = string.Empty;

    // Optional real-world coordinates. When all four are present the journey is
    // planned on OpenStreetMap road data instead of the built-in sample graph.
    [Range(-90, 90, ErrorMessage = "startLat must be a latitude between -90 and 90.")]
    public double? StartLat { get; set; }

    [Range(-180, 180, ErrorMessage = "startLng must be a longitude between -180 and 180.")]
    public double? StartLng { get; set; }

    [Range(-90, 90, ErrorMessage = "destLat must be a latitude between -90 and 90.")]
    public double? DestLat { get; set; }

    [Range(-180, 180, ErrorMessage = "destLng must be a longitude between -180 and 180.")]
    public double? DestLng { get; set; }
}
