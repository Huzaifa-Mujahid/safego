using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Geo;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Place search for the journey picker.
/// Backed by OpenStreetMap (Nominatim + Photon) and a built-in landmark index —
/// free, no API key.
/// Controllers contain NO logic — they only call the service.
/// </summary>
[ApiController]
[Route("api/geo")]
public class GeoController : ControllerBase
{
    private readonly PlaceSearchService _places;

    public GeoController(PlaceSearchService places)
    {
        _places = places;
    }

    /// <summary>
    /// GET /api/geo/search?q=g-11&amp;limit=8 — real places with coordinates.
    /// An empty q returns a featured list so the picker is never blank.
    /// local=true answers from the built-in index only (instant typeahead).
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] int limit = 8,
        [FromQuery] string? country = "pk",
        [FromQuery] bool local = false,
        CancellationToken cancellationToken = default)
    {
        var results = await _places.SearchAsync(q, limit, country, local, cancellationToken);
        return Ok(results);
    }

    /// <summary>
    /// GET /api/geo/reverse?lat=33.6688&amp;lng=72.9989 — a readable name for a GPS point.
    /// Used by "Use my current location".
    /// </summary>
    [HttpGet("reverse")]
    public async Task<IActionResult> Reverse(
        [FromQuery] double lat,
        [FromQuery] double lng,
        CancellationToken cancellationToken = default)
    {
        if (lat is < -90 or > 90 || lng is < -180 or > 180)
            return BadRequest(new { message = "lat must be between -90 and 90, lng between -180 and 180." });

        var place = await _places.ReverseAsync(lat, lng, cancellationToken);
        return Ok(place);
    }
}
