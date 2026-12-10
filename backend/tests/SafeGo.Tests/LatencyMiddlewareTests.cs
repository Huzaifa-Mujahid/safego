using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SafeGo.Api.Middleware;

namespace SafeGo.Tests;

public class LatencyMiddlewareTests
{
    private static IConfiguration BuildConfig(string path, bool enabled = true) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Latency:Enabled"] = enabled ? "true" : "false",
                ["Latency:LogPath"] = path,
            })
            .Build();

    private static LatencyLoggingMiddleware BuildMiddleware(
        string path,
        RequestDelegate next,
        bool enabled = true) =>
        new(next, NullLogger<LatencyLoggingMiddleware>.Instance, BuildConfig(path, enabled));

    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"safego-latency-{Guid.NewGuid():N}.csv");

    private static DefaultHttpContext Request(string method, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Response.StatusCode = 200;
        return context;
    }

    [Fact]
    public async Task Invoke_WritesHeaderOnce_AndOneLinePerRequest()
    {
        var path = TempFile();
        try
        {
            var middleware = BuildMiddleware(path, _ => Task.CompletedTask);

            var first = Request("GET", "/api/health");
            await middleware.InvokeAsync(first);

            var second = Request("POST", "/api/journeys");
            second.Response.StatusCode = 201;
            await middleware.InvokeAsync(second);

            var lines = await File.ReadAllLinesAsync(path);

            Assert.Equal(3, lines.Length);
            Assert.Equal("timestampUtc,method,path,status,durationMs", lines[0]);
            Assert.Equal(1, lines.Count(l => l == "timestampUtc,method,path,status,durationMs"));

            var firstColumns = lines[1].Split(',');
            Assert.Equal("GET", firstColumns[1]);
            Assert.Equal("/api/health", firstColumns[2]);
            Assert.Equal("200", firstColumns[3]);

            var secondColumns = lines[2].Split(',');
            Assert.Equal("POST", secondColumns[1]);
            Assert.Equal("/api/journeys", secondColumns[2]);
            Assert.Equal("201", secondColumns[3]);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Theory]
    [InlineData("/swagger")]
    [InlineData("/swagger/index.html")]
    [InlineData("/swagger/v1/swagger.json")]
    [InlineData("/charts/peak_hours.png")]
    public async Task Invoke_SkipsSwaggerAndCharts(string requestPath)
    {
        var path = TempFile();
        try
        {
            var middleware = BuildMiddleware(path, _ => Task.CompletedTask);

            await middleware.InvokeAsync(Request("GET", requestPath));

            Assert.False(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public async Task Invoke_WhenDisabled_WritesNothing()
    {
        var path = TempFile();
        try
        {
            var middleware = BuildMiddleware(path, _ => Task.CompletedTask, enabled: false);

            await middleware.InvokeAsync(Request("GET", "/api/health"));

            Assert.False(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
