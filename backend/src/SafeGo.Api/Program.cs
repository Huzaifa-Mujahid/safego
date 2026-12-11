using SafeGo.Api.Data;
using SafeGo.Api.Geo;
using SafeGo.Api.Hubs;
using SafeGo.Api.Middleware;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;
using SafeGo.Core.Events;
using SafeGo.Core.Graph;
using SafeGo.Core.History;
using SafeGo.Core.Routing;
using SafeGo.Core.Storage;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Dependency Injection
// ---------------------------------------------------------------------------

// Core singletons (pure DSA — no NuGet)
builder.Services.AddSingleton<RoadGraph>(_ => SampleGraph.Build());
builder.Services.AddSingleton<RouteFinder>();
builder.Services.AddSingleton<JourneyStore>();

// Real-world places and routes: OpenStreetMap data, no API key.
builder.Services.AddHttpClient();
builder.Services.AddSingleton<PlaceSearchService>();
builder.Services.AddSingleton<RoadRouteService>();

// Persistence — Supabase in production, overridable in tests
builder.Services.AddSingleton<IJourneyRepository, SupabaseJourneyRepository>();

// Application service
builder.Services.AddSingleton<JourneyService>();

// Phase 2 — event queue, priority queue and the background worker
builder.Services.AddSingleton<EventProcessor>();
builder.Services.AddSingleton<EventService>();
builder.Services.AddSingleton<EventProcessingWorker>();
builder.Services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<EventProcessingWorker>());

// Phase 7 — live SOS alerts over SignalR
builder.Services.AddSignalR();
builder.Services.AddSingleton<IAlertService, AlertService>();

// Phase 3 — linked-list timelines and the timeline endpoint
builder.Services.AddSingleton<JourneyTimelines>();
builder.Services.AddSingleton<TimelineService>();

// Phase 4 — history (merge sort + binary search)
builder.Services.AddSingleton<HistoryQueryService>();

// Dashboard charts read from wwwroot/charts (written by the Python analysis)
builder.Services.AddSingleton<IChartCatalogService, ChartCatalogService>();

// ---------------------------------------------------------------------------
// HTTP / API infrastructure
// ---------------------------------------------------------------------------
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Return our standard { "message": "..." } shape for validation errors
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Invalid request.";

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new { message = firstError });
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SafeGo API", Version = "v1" });
});

// CORS — allow any origin in Development so the phone on the LAN can call the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCors", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Listen on 0.0.0.0:5000 so the phone on the same Wi-Fi can reach this API
if (builder.Environment.IsDevelopment())
    builder.WebHost.UseUrls("http://0.0.0.0:5000");

// ---------------------------------------------------------------------------
// Build the app
// ---------------------------------------------------------------------------
var app = builder.Build();

// Phase 7 — one latency line per request (feeds the Computer Networks report).
app.UseMiddleware<LatencyLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("DevCors");
}

// Global error handler — converts any unhandled exception to { "message": "..." }
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async ctx =>
    {
        var feature = ctx.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        var ex = feature?.Error;

        ctx.Response.ContentType = "application/json";

        if (ex is NoRouteFoundException)
        {
            ctx.Response.StatusCode = 404;
            await ctx.Response.WriteAsJsonAsync(new { message = "No route found" });
        }
        else if (ex is JourneyNotFoundException)
        {
            ctx.Response.StatusCode = 404;
            await ctx.Response.WriteAsJsonAsync(new { message = "Journey not found" });
        }
        else if (ex is ArgumentException argument)
        {
            // Bad query values (history filters, event types): a clean 400, not a 500.
            ctx.Response.StatusCode = 400;
            await ctx.Response.WriteAsJsonAsync(new { message = argument.Message });
        }
        else
        {
            ctx.Response.StatusCode = 500;
            var msg = app.Environment.IsDevelopment() ? ex?.Message : "An unexpected error occurred.";
            await ctx.Response.WriteAsJsonAsync(new { message = msg });
        }
    });
});

// Serve static files from wwwroot (charts/ will be here in Phase 5)
app.UseStaticFiles();

app.UseAuthorization();
app.MapControllers();

// Phase 7 — live alert hub (clients listen for "SosAlert")
app.MapHub<AlertsHub>("/hubs/alerts");

// ---------------------------------------------------------------------------
// Startup: load existing journeys into memory
// ---------------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var journeyService = scope.ServiceProvider.GetRequiredService<JourneyService>();
    await journeyService.InitializeAsync();

    // Phase 3: rebuild every in-memory timeline from the stored events (in time order).
    var store = scope.ServiceProvider.GetRequiredService<JourneyStore>();
    var timelines = scope.ServiceProvider.GetRequiredService<JourneyTimelines>();
    var repository = scope.ServiceProvider.GetRequiredService<IJourneyRepository>();

    foreach (var journey in store.All())
    {
        var storedEvents = await repository.GetEventsAsync(journey.Id);
        timelines.FillIfEmpty(journey.Id, storedEvents);
    }
}

app.Run();

// Make Program accessible to WebApplicationFactory in tests
public partial class Program { }
