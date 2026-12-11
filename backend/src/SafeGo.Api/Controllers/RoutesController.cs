using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Dtos;
using SafeGo.Api.Geo;
using SafeGo.Core.Models;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Real-world route planning.
/// Geometry comes from OpenStreetMap; the path is selected by our Dijkstra.
/// </summary>
[ApiController]
[Route("api/routes")]
public class RoutesController : ControllerBase
{
    private readonly RoadRouteService _router;

    public RoutesController(RoadRouteService router)
    {
        _router = router;
    }

    /// <summary>POST /api/routes — plan a walking route between two coordinates.</summary>
    [HttpPost]
    public async Task<IActionResult> Plan([FromBody] RouteRequest req, CancellationToken cancellationToken)
    {
        var from = new GeoPoint(req.FromLat, req.FromLng);
        var to = new GeoPoint(req.ToLat, req.ToLng);

        if (from.DistanceTo(to) < 5)
            return BadRequest(new { message = "Start and destination are the same place." });

        RoutePlan plan = await _router.PlanAsync(from, to, cancellationToken);

        return Ok(new RoutePlanResponse
        {
            Geometry = plan.Geometry
                .Select(p => new RoutePointDto { Lat = p.Lat, Lng = p.Lng })
                .ToList(),
            DistanceMeters = plan.DistanceMeters,
            EtaMinutes = plan.EtaMinutes,
            Nodes = plan.Nodes,
            Edges = plan.Edges,
            AlgorithmMs = plan.AlgorithmMs,
            Source = plan.Source,
        });
    }
}
