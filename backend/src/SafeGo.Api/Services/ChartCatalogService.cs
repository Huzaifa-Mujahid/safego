using System.Text.Json;
using SafeGo.Api.Dtos;

namespace SafeGo.Api.Services;

/// <summary>
/// Reads PNG files and insights.json from the chart folder.
/// The folder comes from configuration ("Charts:Folder"), default wwwroot/charts.
/// Never throws: a missing or broken file simply returns an empty result.
/// </summary>
public class ChartCatalogService : IChartCatalogService
{
    private const string DefaultFolder = "wwwroot/charts";
    private const string InsightsFileName = "insights.json";

    // Friendly titles for the eight charts from the analysis pipeline.
    private static readonly Dictionary<string, string> KnownTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sos_per_hour"] = "SOS events per hour",
        ["journeys_per_day"] = "Journeys per day",
        ["eta_distribution"] = "ETA distribution",
        ["event_types"] = "Event types",
        ["hour_weekday_heatmap"] = "Events by weekday and hour",
        ["eta_by_route"] = "ETA by route",
        ["risky_places"] = "Riskiest places",
        ["correlation"] = "Correlation",
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _folder;

    public ChartCatalogService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var folder = configuration["Charts:Folder"];
        if (string.IsNullOrWhiteSpace(folder))
            folder = DefaultFolder;

        _folder = Path.IsPathRooted(folder)
            ? folder
            : Path.Combine(environment.ContentRootPath, folder);
    }

    /// <inheritdoc />
    public DashboardResponse GetCatalog()
    {
        var response = new DashboardResponse();

        if (!Directory.Exists(_folder))
            return response;

        response.Charts = Directory
            .GetFiles(_folder, "*.png")
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .Select(path => ToChartInfo(path))
            .ToArray();

        var insights = ReadInsights();
        response.Insights = insights.Insights;
        response.GeneratedAt = insights.GeneratedAt;

        return response;
    }

    private static ChartInfo ToChartInfo(string path)
    {
        var fileName = Path.GetFileName(path);
        var name = Path.GetFileNameWithoutExtension(path);

        return new ChartInfo
        {
            Name = name,
            Title = TitleFor(name),
            Url = $"/charts/{fileName}",
        };
    }

    /// <summary>Known title when we have one, otherwise the name with spaces and a capital letter.</summary>
    private static string TitleFor(string name)
    {
        if (KnownTitles.TryGetValue(name, out var title))
            return title;

        var words = name.Replace('_', ' ').Trim();
        if (words.Length == 0)
            return name;

        return char.ToUpperInvariant(words[0]) + words[1..];
    }

    /// <summary>Reads insights.json; missing or broken file gives empty values, never an exception.</summary>
    private (string? GeneratedAt, string[] Insights) ReadInsights()
    {
        var path = Path.Combine(_folder, InsightsFileName);
        if (!File.Exists(path))
            return (null, Array.Empty<string>());

        try
        {
            var payload = JsonSerializer.Deserialize<InsightsFile>(File.ReadAllText(path), JsonOptions);
            return (payload?.GeneratedAt, payload?.Insights ?? Array.Empty<string>());
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return (null, Array.Empty<string>());
        }
    }

    // Shape of the file written by analysis/run_analysis.py.
    private sealed class InsightsFile
    {
        public string? GeneratedAt { get; set; }
        public string[]? Insights { get; set; }
    }
}
