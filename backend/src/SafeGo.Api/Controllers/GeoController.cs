using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Geo;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Place search for the journey picker.
/// Backed by OpenStreetMap Nominatim — free, no API key.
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
    /// GET /api/geo/search?q=g-11&amp;limit=6 — real places with coordinates.
    /// An empty q returns a curated list so the picker is never blank.
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] int limit = 6,
        [FromQuery] string? country = "pk",
        CancellationToken cancellationToken = default)
    {
        var results = await _places.SearchAsync(q, limit, country, cancellationToken);
        return Ok(results);
    }
}
