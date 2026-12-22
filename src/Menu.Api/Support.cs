using System.Text.Json;
using Menu.Core.Data;
using Menu.Core.Queue;
using Microsoft.AspNetCore.SignalR;
using Npgsql;

namespace Menu.Api;

public sealed class ProgressHub : Hub
{
    public Task Watch(Guid menuId) => Groups.AddToGroupAsync(Context.ConnectionId, "menu:" + menuId.ToString("N"));
}

public sealed record ProgressMessage(Guid MenuId, string Status, string Stage);

public sealed class ProgressRelay(NpgsqlDataSource db, IHubContext<ProgressHub> hub, ILogger<ProgressRelay> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await db.OpenConnectionAsync(stoppingToken);
                connection.Notification += (_, e) => _ = RelayAsync(e.Payload);
                await using (var listen = new NpgsqlCommand($"LISTEN {JobQueue.ProgressChannel}", connection))
                {
                    await listen.ExecuteNonQueryAsync(stoppingToken);
                }

                while (!stoppingToken.IsCancellationRequested)
                {
                    await connection.WaitAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Progress listener dropped");
                await Task.Delay(2000, stoppingToken);
            }
        }
    }

    private async Task RelayAsync(string payload)
    {
        using var doc = JsonDocument.Parse(payload);
        var id = doc.RootElement.GetProperty("menuId").GetGuid();
        await hub.Clients.Group("menu:" + id.ToString("N")).SendAsync("progress",
            new ProgressMessage(id, doc.RootElement.GetProperty("status").GetString()!, doc.RootElement.GetProperty("stage").GetString()!));
    }
}

public sealed class Housekeeping(NpgsqlDataSource db, ILogger<Housekeeping> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                await using var command = db.CreateCommand(
                    """
                    WITH old AS (SELECT id FROM menus WHERE created_at < now() - interval '7 days' AND files_deleted_at IS NULL AND id <> @sample)
                    UPDATE menus SET files_deleted_at = now() WHERE id IN (SELECT id FROM old);
                    DELETE FROM menu_files f USING menus m WHERE f.menu_id = m.id AND m.files_deleted_at IS NOT NULL;
                    DELETE FROM page_images p USING menus m WHERE p.menu_id = m.id AND m.files_deleted_at IS NOT NULL;
                    DELETE FROM menus WHERE status IN ('processing', 'review', 'failed') AND updated_at < now() - interval '30 days' AND id <> @sample;
                    DELETE FROM jobs WHERE finished_at < now() - interval '30 days';
                    """);
                command.Parameters.AddWithValue("sample", Sample.Id);
                await command.ExecuteNonQueryAsync(stoppingToken);
                await PublishSampleAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Housekeeping failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishSampleAsync(CancellationToken ct)
    {
        for (var i = 0; i < 40; i++)
        {
            await using var command = db.CreateCommand(
                """
                UPDATE menus SET status = 'published', slug = 'sample-cafe', published = jsonb_set(draft, '{name}', '"Café Demo"'), published_at = now(), theme = 'paper'
                WHERE id = @id AND status = 'review'
                RETURNING 1
                """);
            command.Parameters.AddWithValue("id", Sample.Id);
            if (await command.ExecuteScalarAsync(ct) is not null)
            {
                logger.LogInformation("Sample menu published at /m/sample-cafe");
                return;
            }

            await using var check = db.CreateCommand("SELECT status FROM menus WHERE id = @id");
            check.Parameters.AddWithValue("id", Sample.Id);
            if (await check.ExecuteScalarAsync(ct) is not "processing")
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
    }
}

public static class Sample
{
    public static readonly Guid Id = Guid.Parse("00000000-0000-7000-8000-00000000c0fe");

    public static async Task SeedAsync(NpgsqlDataSource db, JobQueue queue, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using (var exists = new NpgsqlCommand("SELECT 1 FROM menus WHERE id = @id", connection))
        {
            exists.Parameters.AddWithValue("id", Id);
            if (await exists.ExecuteScalarAsync(ct) is not null)
            {
                return;
            }
        }

        await using var stream = typeof(Sample).Assembly.GetManifestResourceStream("Menu.Api.sample-menu.pdf");
        if (stream is null)
        {
            return;
        }

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO menus (id, edit_token_hash, status, language, file_kind) VALUES (@id, @hash, 'processing', 'en', 'pdf');
            INSERT INTO menu_files (menu_id, idx, content_type, data) VALUES (@id, 0, 'application/pdf', @data);
            """, connection, transaction))
        {
            insert.Parameters.AddWithValue("id", Id);
            insert.Parameters.AddWithValue("hash", Tokens.Hash(Tokens.NewEditToken()));
            insert.Parameters.AddWithValue("data", buffer.ToArray());
            await insert.ExecuteNonQueryAsync(ct);
        }

        await queue.EnqueueAsync(connection, transaction, Id, "extract", null, ct);
        await transaction.CommitAsync(ct);
    }
}
