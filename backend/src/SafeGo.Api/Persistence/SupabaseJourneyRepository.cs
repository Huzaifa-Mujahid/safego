using System.Text.Json;
using Npgsql;
using SafeGo.Core.Models;

namespace SafeGo.Api.Persistence;

/// <summary>
/// Reads and writes journey rows in Supabase (PostgreSQL) using Npgsql.
/// All queries are parameterized — no string concatenation.
/// </summary>
public class SupabaseJourneyRepository : IJourneyRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public SupabaseJourneyRepository(IConfiguration configuration)
    {
        var connectionString = configuration["Supabase:ConnectionString"]
            ?? throw new InvalidOperationException("Supabase:ConnectionString is not configured.");

        _dataSource = NpgsqlDataSource.Create(connectionString);
    }

    /// <summary>
    /// Inserts a journey row. Does nothing if the ID already exists (idempotent).
    /// </summary>
    public async Task SaveAsync(Journey journey)
    {
        const string sql = """
            INSERT INTO journeys (id, user_id, start_place, destination, route, eta_minutes, status, is_synthetic, created_at)
            VALUES (@id, @userId, @start, @destination, @route::jsonb, @eta, @status, @isSynthetic, @createdAt)
            ON CONFLICT (id) DO NOTHING
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", journey.Id);
        cmd.Parameters.AddWithValue("userId", journey.UserId);
        cmd.Parameters.AddWithValue("start", journey.Start);
        cmd.Parameters.AddWithValue("destination", journey.Destination);
        cmd.Parameters.AddWithValue("route", JsonSerializer.Serialize(journey.Route));
        cmd.Parameters.AddWithValue("eta", journey.EtaMinutes);
        cmd.Parameters.AddWithValue("status", journey.Status);
        cmd.Parameters.AddWithValue("isSynthetic", journey.IsSynthetic);
        cmd.Parameters.AddWithValue("createdAt", journey.CreatedAt);

        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Returns the journey with the given ID, or null.</summary>
    public async Task<Journey?> GetAsync(string id)
    {
        const string sql = """
            SELECT id, user_id, start_place, destination, route, eta_minutes, status, is_synthetic, created_at
            FROM journeys
            WHERE id = @id
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return MapRow(reader);
    }

    /// <summary>Returns all journey rows.</summary>
    public async Task<IReadOnlyList<Journey>> GetAllAsync()
    {
        const string sql = """
            SELECT id, user_id, start_place, destination, route, eta_minutes, status, is_synthetic, created_at
            FROM journeys
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();

        var list = new List<Journey>();
        while (await reader.ReadAsync())
            list.Add(MapRow(reader));

        return list.AsReadOnly();
    }

    /// <summary>Inserts one journey event and fills its Id.</summary>
    public async Task SaveEventAsync(JourneyEvent journeyEvent)
    {
        const string sql = """
            INSERT INTO journey_events (journey_id, event_type, priority, place, note, is_synthetic, created_at)
            VALUES (@journeyId, @eventType, @priority, @place, @note, @isSynthetic, @createdAt)
            RETURNING id
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("journeyId", journeyEvent.JourneyId);
        cmd.Parameters.AddWithValue("eventType", journeyEvent.EventType);
        cmd.Parameters.AddWithValue("priority", (short)journeyEvent.Priority);
        cmd.Parameters.AddWithValue("place", (object?)journeyEvent.Place ?? DBNull.Value);
        cmd.Parameters.AddWithValue("note", (object?)journeyEvent.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("isSynthetic", journeyEvent.IsSynthetic);
        cmd.Parameters.AddWithValue("createdAt", journeyEvent.CreatedAt);

        journeyEvent.Id = (long)(await cmd.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("Inserting the event returned no id."));
    }

    /// <summary>Returns the events of one journey, oldest first.</summary>
    public async Task<IReadOnlyList<JourneyEvent>> GetEventsAsync(string journeyId)
    {
        const string sql = """
            SELECT id, journey_id, event_type, priority, place, note, is_synthetic, created_at
            FROM journey_events
            WHERE journey_id = @journeyId
            ORDER BY created_at, id
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("journeyId", journeyId);

        await using var reader = await cmd.ExecuteReaderAsync();

        var list = new List<JourneyEvent>();
        while (await reader.ReadAsync())
            list.Add(MapEventRow(reader));

        return list.AsReadOnly();
    }

    /// <summary>Updates the status of one journey.</summary>
    public async Task UpdateStatusAsync(string journeyId, string status)
    {
        const string sql = "UPDATE journeys SET status = @status WHERE id = @id";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("id", journeyId);

        await cmd.ExecuteNonQueryAsync();
    }

    // maps a data-reader row to a JourneyEvent object
    private static JourneyEvent MapEventRow(NpgsqlDataReader r) => new()
    {
        Id          = r.GetInt64(0),
        JourneyId   = r.GetString(1),
        EventType   = r.GetString(2),
        Priority    = (EventPriority)r.GetInt16(3),
        Place       = r.IsDBNull(4) ? null : r.GetString(4),
        Note        = r.IsDBNull(5) ? null : r.GetString(5),
        IsSynthetic = r.GetBoolean(6),
        CreatedAt   = r.GetDateTime(7),
    };

    // maps a data-reader row to a Journey object
    private static Journey MapRow(NpgsqlDataReader r)
    {
        var routeJson = r.GetString(4);
        var route = JsonSerializer.Deserialize<List<string>>(routeJson) ?? new List<string>();

        return new Journey
        {
            Id          = r.GetString(0),
            UserId      = r.GetString(1),
            Start       = r.GetString(2),
            Destination = r.GetString(3),
            Route       = route,
            EtaMinutes  = r.GetInt32(5),
            Status      = r.GetString(6),
            IsSynthetic = r.GetBoolean(7),
            CreatedAt   = r.GetDateTime(8),
        };
    }
}
