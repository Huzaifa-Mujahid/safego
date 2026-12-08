using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Dtos;
using SafeGo.Api.Services;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Serves the dashboard charts written by the Python analysis pipeline.
/// Controllers contain no file logic — they only call IChartCatalogService.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IChartCatalogService _catalog;

    public DashboardController(IChartCatalogService catalog)
    {
        _catalog = catalog;
    }

    /// <summary>GET /api/dashboard/charts — chart list plus insights.</summary>
    [HttpGet("charts")]
    public ActionResult<DashboardResponse> GetCharts() => Ok(_catalog.GetCatalog());
}
