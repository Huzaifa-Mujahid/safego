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
