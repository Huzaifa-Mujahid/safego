namespace SafeGo.Api.Dtos;

/// <summary>
/// Response for GET /api/dashboard/charts — matches the dashboard contract.
/// </summary>
public class DashboardResponse
{
    public string? GeneratedAt { get; set; }
    public string[] Insights { get; set; } = Array.Empty<string>();
    public ChartInfo[] Charts { get; set; } = Array.Empty<ChartInfo>();
}

/// <summary>One chart file: display name, human title and relative url.</summary>
public class ChartInfo
{
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
}
