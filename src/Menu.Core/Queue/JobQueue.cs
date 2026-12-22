using Npgsql;

namespace Menu.Core.Queue;

public sealed record ClaimedJob(Guid Id, Guid MenuId, string Kind, string? TargetLanguage, int Attempts);

public sealed class JobQueue(NpgsqlDataSource dataSource)
{
    public const string QueuedChannel = "menu_queued";
    public const string ProgressChannel = "menu_progress";
    public const int MaxAttempts = 2;
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(4);

    public async Task<Guid> EnqueueAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid menuId, string kind, string? targetLanguage, CancellationToken ct)
    {
        var id = Guid.CreateVersion7();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO jobs (id, menu_id, kind, target_language, status) VALUES (@id, @menu, @kind, @lang, 'queued');
            SELECT pg_notify(@channel, @id::text);
            """, connection, transaction);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("menu", menuId);
        command.Parameters.AddWithValue("kind", kind);
        command.Parameters.AddWithValue("lang", (object?)targetLanguage ?? DBNull.Value);
        command.Parameters.AddWithValue("channel", QueuedChannel);
        await command.ExecuteNonQueryAsync(ct);
        return id;
    }

    public async Task<bool> HasWorkAsync(CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT EXISTS (SELECT 1 FROM jobs WHERE (status = 'queued' AND run_after <= now()) OR (status = 'running' AND locked_until < now()))");
        return (bool)(await command.ExecuteScalarAsync(ct))!;
    }

    public async Task<ClaimedJob?> ClaimAsync(CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            """
            WITH next AS (
                SELECT id FROM jobs
                WHERE (status = 'queued' AND run_after <= now()) OR (status = 'running' AND locked_until < now())
                ORDER BY run_after
                LIMIT 1
                FOR UPDATE SKIP LOCKED
            )
            UPDATE jobs j SET status = 'running', stage = 'starting', attempts = j.attempts + 1, locked_until = now() + @lease
            FROM next WHERE j.id = next.id
            RETURNING j.id, j.menu_id, j.kind, j.target_language, j.attempts
            """);
        command.Parameters.AddWithValue("lease", Lease);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new ClaimedJob(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetInt32(4))
            : null;
    }

    public async Task ProgressAsync(ClaimedJob job, string stage, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            """
            UPDATE jobs SET stage = @stage WHERE id = @id;
            SELECT pg_notify(@channel, json_build_object('menuId', @menu, 'jobId', @id, 'status', 'running', 'stage', @stage)::text);
            """);
        command.Parameters.AddWithValue("id", job.Id);
        command.Parameters.AddWithValue("menu", job.MenuId);
        command.Parameters.AddWithValue("stage", stage);
        command.Parameters.AddWithValue("channel", ProgressChannel);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task FinishAsync(ClaimedJob job, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            """
            UPDATE jobs SET status = 'done', stage = 'done', finished_at = now(), locked_until = NULL WHERE id = @id;
            SELECT pg_notify(@channel, json_build_object('menuId', @menu, 'jobId', @id, 'status', 'done', 'stage', 'done')::text);
            """);
        command.Parameters.AddWithValue("id", job.Id);
        command.Parameters.AddWithValue("menu", job.MenuId);
        command.Parameters.AddWithValue("channel", ProgressChannel);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<string> FailAsync(ClaimedJob job, string code, string message, bool retryable, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            """
            UPDATE jobs
            SET status = CASE WHEN @retry AND attempts < @max THEN 'queued' ELSE 'failed' END,
                stage = CASE WHEN @retry AND attempts < @max THEN 'queued' ELSE 'failed' END,
                run_after = now() + make_interval(secs => 15 * attempts),
                locked_until = NULL,
                finished_at = CASE WHEN @retry AND attempts < @max THEN NULL ELSE now() END,
                error_code = @code, error_message = @message
            WHERE id = @id
            RETURNING status
            """);
        command.Parameters.AddWithValue("id", job.Id);
        command.Parameters.AddWithValue("retry", retryable);
        command.Parameters.AddWithValue("max", MaxAttempts);
        command.Parameters.AddWithValue("code", code);
        command.Parameters.AddWithValue("message", message);
        var status = (string)(await command.ExecuteScalarAsync(ct))!;
        if (status == "failed" && job.Kind == "extract")
        {
            await using var menu = dataSource.CreateCommand("UPDATE menus SET status = 'failed', updated_at = now() WHERE id = @menu AND status = 'processing'");
            menu.Parameters.AddWithValue("menu", job.MenuId);
            await menu.ExecuteNonQueryAsync(ct);
        }

        await using var notify = dataSource.CreateCommand("SELECT pg_notify(@channel, json_build_object('menuId', @menu, 'jobId', @id, 'status', @status, 'stage', @status)::text)");
        notify.Parameters.AddWithValue("channel", ProgressChannel);
        notify.Parameters.AddWithValue("menu", job.MenuId);
        notify.Parameters.AddWithValue("id", job.Id);
        notify.Parameters.AddWithValue("status", status);
        await notify.ExecuteNonQueryAsync(ct);
        return status;
    }
}
