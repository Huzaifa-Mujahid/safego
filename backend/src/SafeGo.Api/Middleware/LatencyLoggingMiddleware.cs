using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace SafeGo.Api.Middleware;

/// <summary>
/// Appends one CSV line per request to backend/logs/latency.csv (Phase 7).
/// The file feeds the latency section of the Computer Networks report.
/// A logging failure never breaks a request.
/// </summary>
public class LatencyLoggingMiddleware
{
    private const string Header = "timestampUtc,method,path,status,durationMs";
    private static readonly object FileLock = new();

    private readonly RequestDelegate _next;
    private readonly ILogger<LatencyLoggingMiddleware> _logger;
    private readonly bool _enabled;
    private readonly string _logFilePath;

    public LatencyLoggingMiddleware(
        RequestDelegate next,
        ILogger<LatencyLoggingMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _enabled = configuration.GetValue("Latency:Enabled", true);
        _logFilePath = configuration["Latency:LogPath"] ?? ResolveDefaultPath();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_enabled || ShouldSkip(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var timestamp = DateTime.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            WriteLine(timestamp, context, stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    // Swagger UI and chart images are noise for the network report.
    private static bool ShouldSkip(PathString path)
    {
        var value = path.Value;
        if (string.IsNullOrEmpty(value))
            return false;

        return value.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("/charts", StringComparison.OrdinalIgnoreCase);
    }

    private void WriteLine(DateTime timestamp, HttpContext context, double durationMs)
    {
        try
        {
            var line = string.Join(
                ',',
                timestamp.ToString("O", CultureInfo.InvariantCulture),
                Csv(context.Request.Method),
                Csv(context.Request.Path.Value ?? "/"),
                context.Response.StatusCode.ToString(CultureInfo.InvariantCulture),
                durationMs.ToString("F2", CultureInfo.InvariantCulture));

            lock (FileLock)
            {
                var folder = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(folder))
                    Directory.CreateDirectory(folder);

                // Write the header only when the file is new or empty.
                var needsHeader = !File.Exists(_logFilePath)
                    || new FileInfo(_logFilePath).Length == 0;

                using var writer = new StreamWriter(
                    _logFilePath, append: true, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                if (needsHeader)
                    writer.WriteLine(Header);

                writer.WriteLine(line);
            }
        }
        catch (Exception ex)
        {
            // Logging must never break a request.
            _logger.LogWarning(ex, "Could not write the latency log.");
        }
    }

    private static string Csv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }

    /// <summary>
    /// Walks up from the build output to the backend folder so the file is always
    /// backend/logs/latency.csv, wherever the app is started from.
    /// </summary>
    private static string ResolveDefaultPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null &&
               !directory.Name.Equals("backend", StringComparison.OrdinalIgnoreCase))
        {
            directory = directory.Parent;
        }

        var root = directory?.FullName ?? Directory.GetCurrentDirectory();
        return Path.Combine(root, "logs", "latency.csv");
    }
}
