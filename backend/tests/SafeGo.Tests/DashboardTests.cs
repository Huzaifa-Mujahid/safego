using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using SafeGo.Api.Dtos;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;

namespace SafeGo.Tests;

/// <summary>
/// Tests for the dashboard chart catalog. Every test uses a temporary folder,
/// never the real wwwroot/charts.
/// </summary>
public class DashboardTests
{
    private const string InsightsJson =
        """{"generatedAt":"2026-12-08T15:00:00+00:00","insights":["Night risk is high","C is risky"]}""";

    [Fact]
    public void GetCatalog_ReturnsChartsSortedWithTitlesAndUrls()
    {
        var folder = CreateChartFolder();
        try
        {
            WriteFile(folder, "sos_per_hour.png");
            WriteFile(folder, "zzz_custom_chart.png");
            File.WriteAllText(Path.Combine(folder, "insights.json"), InsightsJson);

            var catalog = CreateService(folder).GetCatalog();

            Assert.Equal(
                new[] { "sos_per_hour", "zzz_custom_chart" },
                catalog.Charts.Select(chart => chart.Name));
            Assert.Equal("SOS events per hour", catalog.Charts[0].Title);
            Assert.Equal("Zzz custom chart", catalog.Charts[1].Title);
            Assert.Equal("/charts/sos_per_hour.png", catalog.Charts[0].Url);
            Assert.Equal("2026-12-08T15:00:00+00:00", catalog.GeneratedAt);
            Assert.Equal(new[] { "Night risk is high", "C is risky" }, catalog.Insights);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void GetCatalog_EmptyFolder_ReturnsEmptyPayload()
    {
        var folder = CreateChartFolder();
        try
        {
            var catalog = CreateService(folder).GetCatalog();

            Assert.Empty(catalog.Charts);
            Assert.Empty(catalog.Insights);
            Assert.Null(catalog.GeneratedAt);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void GetCatalog_MissingFolder_DoesNotThrow()
    {
        var folder = Path.Combine(Path.GetTempPath(), "safego-missing-" + Guid.NewGuid().ToString("N"));

        var catalog = CreateService(folder).GetCatalog();

        Assert.Empty(catalog.Charts);
        Assert.Empty(catalog.Insights);
        Assert.Null(catalog.GeneratedAt);
    }

    [Fact]
    public void GetCatalog_BrokenInsightsFile_ReturnsEmptyInsights()
    {
        var folder = CreateChartFolder();
        try
        {
            WriteFile(folder, "correlation.png");
            File.WriteAllText(Path.Combine(folder, "insights.json"), "{ this is not json");

            var catalog = CreateService(folder).GetCatalog();

            Assert.Single(catalog.Charts);
            Assert.Empty(catalog.Insights);
            Assert.Null(catalog.GeneratedAt);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task GetCharts_Returns200_WithOverriddenFolder()
    {
        var folder = CreateChartFolder();
        try
        {
            WriteFile(folder, "correlation.png");
            File.WriteAllText(Path.Combine(folder, "insights.json"), InsightsJson);

            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    // Point the service at the temporary folder instead of wwwroot/charts.
                    builder.UseSetting("Charts:Folder", folder);
                    builder.UseSetting("Latency:Enabled", "false");

                    builder.ConfigureServices(services =>
                    {
                        // Avoid touching Supabase during the test.
                        var descriptor = services.SingleOrDefault(
                            d => d.ServiceType == typeof(IJourneyRepository));
                        if (descriptor is not null)
                            services.Remove(descriptor);

                        services.AddSingleton<IJourneyRepository, InMemoryJourneyRepository>();
                    });
                });

            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/dashboard/charts");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var payload = await response.Content.ReadFromJsonAsync<DashboardResponse>();
            Assert.NotNull(payload);
            Assert.Single(payload.Charts);
            Assert.Equal("correlation", payload.Charts[0].Name);
            Assert.Equal("Correlation", payload.Charts[0].Title);
            Assert.Equal("/charts/correlation.png", payload.Charts[0].Url);
            Assert.Equal(2, payload.Insights.Length);
            Assert.Equal("2026-12-08T15:00:00+00:00", payload.GeneratedAt);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static ChartCatalogService CreateService(string folder)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Charts:Folder"] = folder,
            })
            .Build();

        var environment = new StubEnvironment { ContentRootPath = folder };
        return new ChartCatalogService(configuration, environment);
    }

    private static string CreateChartFolder()
    {
        var folder = Path.Combine(
            Path.GetTempPath(),
            "safego-charts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void WriteFile(string folder, string fileName)
    {
        File.WriteAllBytes(Path.Combine(folder, fileName), new byte[] { 137, 80, 78, 71 });
    }

    // Minimal IWebHostEnvironment so the service can resolve relative folders.
    private sealed class StubEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "SafeGo.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
