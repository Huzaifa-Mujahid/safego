using SafeGo.Api.Dtos;

namespace SafeGo.Api.Services;

/// <summary>
/// Reads the chart folder and returns the dashboard payload.
/// Behind an interface so the controller can be tested and the folder overridden.
/// </summary>
public interface IChartCatalogService
{
    /// <summary>Returns the chart list plus the insights written by the Python pipeline.</summary>
    DashboardResponse GetCatalog();
}
