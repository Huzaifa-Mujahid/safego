using System.ComponentModel.DataAnnotations;

namespace SafeGo.Api.Dtos;

/// <summary>Request body for POST /api/routes.</summary>
public class RouteRequest
{
    [Range(-90, 90, ErrorMessage = "fromLat must be a latitude between -90 and 90.")]
    public double FromLat { get; set; }

    [Range(-180, 180, ErrorMessage = "fromLng must be a longitude between -180 and 180.")]
    public double FromLng { get; set; }

    [Range(-90, 90, ErrorMessage = "toLat must be a latitude between -90 and 90.")]
    public double ToLat { get; set; }

    [Range(-180, 180, ErrorMessage = "toLng must be a longitude between -180 and 180.")]
    public double ToLng { get; set; }
}
