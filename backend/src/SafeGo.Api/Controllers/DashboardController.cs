using Microsoft.AspNetCore.Mvc;

namespace SafeGo.Api.Controllers;

// Phase 5 stub — DashboardController will serve chart metadata.
// Do NOT implement yet.
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    [HttpGet("charts")]
    public IActionResult GetCharts()
        => StatusCode(501, new { message = "Dashboard endpoint not implemented yet (Phase 5)." });
}
