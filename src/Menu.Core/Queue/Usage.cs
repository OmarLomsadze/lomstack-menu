using Npgsql;

namespace Menu.Core.Queue;

public sealed class UsageOptions
{
    public int DailyExtractions { get; set; } = 25;
    public int DailyNeurons { get; set; } = 9000;
}

public sealed record UsageToday(int Extractions, int Translations, int Neurons, int ExtractionLimit, int NeuronLimit)
{
    public bool LimitReached => Extractions >= ExtractionLimit || Neurons >= NeuronLimit;
}

public sealed class UsageCounter(NpgsqlDataSource dataSource, UsageOptions options)
{
    public async Task<UsageToday> TodayAsync(CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand("SELECT extractions, translations, neurons FROM usage_daily WHERE day = (now() AT TIME ZONE 'UTC')::date");
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new UsageToday(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), options.DailyExtractions, options.DailyNeurons)
            : new UsageToday(0, 0, 0, options.DailyExtractions, options.DailyNeurons);
    }

    public async Task<bool> TryReserveAsync(string kind, CancellationToken ct)
    {
        var column = kind == "translate" ? "translations" : "extractions";
        await using var command = dataSource.CreateCommand(
            $"""
            INSERT INTO usage_daily (day, {column}) VALUES ((now() AT TIME ZONE 'UTC')::date, 1)
            ON CONFLICT (day) DO UPDATE SET {column} = usage_daily.{column} + 1
            WHERE usage_daily.extractions + usage_daily.translations < @limit AND usage_daily.neurons < @neurons
            RETURNING 1
            """);
        command.Parameters.AddWithValue("limit", options.DailyExtractions);
        command.Parameters.AddWithValue("neurons", options.DailyNeurons);
        return await command.ExecuteScalarAsync(ct) is not null;
    }

    public async Task AddNeuronsAsync(int neurons, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            "INSERT INTO usage_daily (day, neurons) VALUES ((now() AT TIME ZONE 'UTC')::date, @n) ON CONFLICT (day) DO UPDATE SET neurons = usage_daily.neurons + @n");
        command.Parameters.AddWithValue("n", neurons);
        await command.ExecuteNonQueryAsync(ct);
    }
}
