using System.Security.Cryptography;
using System.Text.Json;
using Menu.Core.Data;
using Menu.Core.Model;
using Npgsql;
using NpgsqlTypes;

namespace Menu.Api;

public sealed record MenuRow(
    Guid Id, string Status, string Language, string FileKind, int PageCount, string? SourceText, string? Extractor, int Neurons, int? ExtractionMs,
    MenuDocument? Draft, MenuDocument? Published, string? Slug, string Theme, string Accent, DateTimeOffset CreatedAt, DateTimeOffset? PublishedAt,
    DateTimeOffset? FilesDeletedAt, string? TakenDownReason);

public sealed record JobRow(Guid Id, string Kind, string Status, string Stage, string? ErrorCode, string? ErrorMessage, DateTimeOffset CreatedAt);

public sealed class MenuStore(NpgsqlDataSource db)
{
    private const string Columns = "id, status, language, file_kind, page_count, source_text, extractor, neurons, extraction_ms, draft, published, slug, theme, accent, created_at, published_at, files_deleted_at, taken_down_reason";

    public async Task<MenuRow?> GetByTokenAsync(Guid id, string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100)
        {
            return null;
        }

        await using var command = db.CreateCommand($"SELECT {Columns}, edit_token_hash FROM menus WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        var stored = (byte[])reader["edit_token_hash"];
        return CryptographicOperations.FixedTimeEquals(stored, Tokens.Hash(token)) ? Read(reader) : null;
    }

    public async Task<MenuRow?> GetBySlugAsync(string slug, CancellationToken ct)
    {
        await using var command = db.CreateCommand($"SELECT {Columns} FROM menus WHERE slug = @slug");
        command.Parameters.AddWithValue("slug", slug);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Read(reader) : null;
    }

    public async Task<MenuRow?> GetAsync(Guid id, CancellationToken ct)
    {
        await using var command = db.CreateCommand($"SELECT {Columns} FROM menus WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Read(reader) : null;
    }

    public async Task<JobRow?> LatestJobAsync(Guid menuId, CancellationToken ct)
    {
        await using var command = db.CreateCommand("SELECT id, kind, status, stage, error_code, error_message, created_at FROM jobs WHERE menu_id = @id ORDER BY created_at DESC LIMIT 1");
        command.Parameters.AddWithValue("id", menuId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new JobRow(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetFieldValue<DateTimeOffset>(6))
            : null;
    }

    public async Task SaveDraftAsync(Guid id, MenuDocument draft, CancellationToken ct)
    {
        await using var command = db.CreateCommand("UPDATE menus SET draft = @draft, updated_at = now() WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.Add(new NpgsqlParameter("draft", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(draft, MenuJson.Options) });
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> PublishAsync(Guid id, string slug, string theme, string accent, MenuDocument published, CancellationToken ct)
    {
        await using var command = db.CreateCommand(
            """
            UPDATE menus SET published = @doc, slug = @slug, theme = @theme, accent = @accent, status = 'published', published_at = now(), updated_at = now()
            WHERE id = @id AND status IN ('review', 'published')
            """);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("slug", slug);
        command.Parameters.AddWithValue("theme", theme);
        command.Parameters.AddWithValue("accent", accent);
        command.Parameters.Add(new NpgsqlParameter("doc", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(published, MenuJson.Options) });
        try
        {
            return await command.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new SlugTakenException();
        }
    }

    public async Task<byte[]?> PageImageAsync(Guid id, int page, CancellationToken ct)
    {
        await using var command = db.CreateCommand("SELECT data FROM page_images WHERE menu_id = @id AND page = @page");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("page", page);
        return (byte[]?)await command.ExecuteScalarAsync(ct);
    }

    public async Task ExecuteAsync(string sql, Guid id, CancellationToken ct)
    {
        await using var command = db.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static MenuRow Read(NpgsqlDataReader r) => new(
        r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt32(4),
        r.IsDBNull(5) ? null : r.GetString(5), r.IsDBNull(6) ? null : r.GetString(6), r.GetInt32(7), r.IsDBNull(8) ? null : r.GetInt32(8),
        r.IsDBNull(9) ? null : JsonSerializer.Deserialize<MenuDocument>(r.GetString(9), MenuJson.Options),
        r.IsDBNull(10) ? null : JsonSerializer.Deserialize<MenuDocument>(r.GetString(10), MenuJson.Options),
        r.IsDBNull(11) ? null : r.GetString(11), r.GetString(12), r.GetString(13), r.GetFieldValue<DateTimeOffset>(14),
        r.IsDBNull(15) ? null : r.GetFieldValue<DateTimeOffset>(15), r.IsDBNull(16) ? null : r.GetFieldValue<DateTimeOffset>(16), r.IsDBNull(17) ? null : r.GetString(17));
}

public sealed class SlugTakenException : Exception;
