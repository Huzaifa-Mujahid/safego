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
}
