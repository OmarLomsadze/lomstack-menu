using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Menu.Core.Extraction;
using Menu.Core.Model;
using Menu.Core.Queue;
using Npgsql;
using NpgsqlTypes;

namespace Menu.Worker.Pipeline;

public sealed record ProcessedMenu(MenuDocument Document, string SourceText, List<PageContent> Pages, string Extractor, ModelUsage Usage, long Milliseconds, int Retries);

public sealed class MenuProcessor(DocumentReader reader, IMenuModel model, ILogger<MenuProcessor> logger)
{
    public async Task<ProcessedMenu> ProcessAsync(string kind, IReadOnlyList<byte[]> files, string? language, Func<string, Task> progress, CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        await progress("reading");
        var pages = kind == "pdf"
            ? await reader.ReadPdfAsync(files[0], progress, ct)
            : await reader.ReadImagesAsync(files, progress, ct);

        var source = new StringBuilder();
        foreach (var page in pages)
        {
            if (source.Length > 0)
            {
                source.Append('\f').Append('\n');
            }

            source.Append(page.Text.Trim());
        }

        var text = source.ToString();
        if (text.Count(char.IsLetter) < 20)
        {
            throw new InputRejected("We couldn't find readable menu text. Try a sharper photo or a PDF with text.");
        }

        var lang = language ?? LanguageGuess.Of(text);
        await progress("understanding");
        ExtractionResult result;
        var retries = 0;
        try
        {
            result = await model.ExtractAsync(text, lang, ct);
        }
        catch (ModelFailure ex) when (ex.Retryable)
        {
            logger.LogInformation("Model answer rejected, retrying once: {Message}", ex.Message);
            retries = 1;
            result = await model.ExtractAsync(text, lang, ct);
        }

        await progress("checking");
        var validated = SourceCheck.Validate(result.Document, text);
        validated.Language = lang;
        if (!validated.AllItems.Any())
        {
            throw new InputRejected("No dishes with prices were found. Check that the file is a menu.");
        }

        return new ProcessedMenu(validated, text, pages, model.Name, result.Usage, clock.ElapsedMilliseconds, retries);
    }

    public async Task<(MenuDocument Document, ModelUsage Usage)> TranslateAsync(MenuDocument draft, string target, CancellationToken ct)
    {
        if (!model.CanTranslate)
        {
            throw new ModelFailure("Translation needs the AI model, which isn't configured on this server.", false);
        }

        var strings = new List<string>();
        foreach (var section in draft.Sections)
        {
            strings.Add(section.Title);
            foreach (var item in section.Items)
            {
                strings.Add(item.Name);
                strings.Add(item.Description ?? "");
            }
        }

        var (translated, usage) = await model.TranslateAsync(strings, draft.Language, target, ct);
        var document = draft.Clone();
        var index = 0;
        foreach (var section in document.Sections)
        {
            section.TitleTranslated = SourceCheck.Clean(translated[index++], 80);
            foreach (var item in section.Items)
            {
                item.NameTranslated = SourceCheck.Clean(translated[index++], SourceCheck.MaxNameLength);
                var description = SourceCheck.Clean(translated[index++], SourceCheck.MaxDescriptionLength);
                item.DescriptionTranslated = item.Description is null || description.Length == 0 ? null : description;
            }
        }

        document.TranslationLanguage = target;
        document.TranslationStatus = "machine";
        return (document, usage);
    }
}

public sealed class MenuWorker(
    JobQueue queue,
    HeavyJobLock heavyLock,
    UsageCounter usage,
    MenuProcessor processor,
    NpgsqlDataSource dataSource,
    ILogger<MenuWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var listener = await dataSource.OpenConnectionAsync(stoppingToken);
        await using (var listen = new NpgsqlCommand($"LISTEN {JobQueue.QueuedChannel}", listener))
        {
            await listen.ExecuteNonQueryAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var worked = false;
            try
            {
                if (await queue.HasWorkAsync(stoppingToken))
                {
                    await using var lease = await heavyLock.TryAcquireAsync(stoppingToken);
                    if (lease is null)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                        continue;
                    }

                    var job = await queue.ClaimAsync(stoppingToken);
                    if (job is not null)
                    {
                        worked = true;
                        await RunAsync(job, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Worker loop error");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }

            if (!worked)
            {
                await listener.WaitAsync(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task RunAsync(ClaimedJob job, CancellationToken stoppingToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            if (job.Kind == "extract")
            {
                await ExtractAsync(job, timeout.Token);
            }
            else
            {
                await TranslateAsync(job, timeout.Token);
            }

            await queue.FinishAsync(job, CancellationToken.None);
        }
        catch (InputRejected ex)
        {
            await queue.FailAsync(job, "input", ex.Message, false, CancellationToken.None);
        }
        catch (ModelFailure ex)
        {
            await queue.FailAsync(job, "model", ex.Message, ex.Retryable, CancellationToken.None);
        }
        catch (Exception ex) when (ex is TimeoutException || (ex is OperationCanceledException && !stoppingToken.IsCancellationRequested))
        {
            await queue.FailAsync(job, "timeout", "Reading this menu took too long.", true, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            await queue.FailAsync(job, "shutdown", "The reader restarted. It will try again.", true, CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Job {Job} crashed", job.Id);
            await queue.FailAsync(job, "error", "Something went wrong while reading this menu.", true, CancellationToken.None);
        }
    }

    private async Task ExtractAsync(ClaimedJob job, CancellationToken ct)
    {
        string kind;
        string? language = null;
        await using (var command = dataSource.CreateCommand("SELECT file_kind FROM menus WHERE id = @id"))
        {
            command.Parameters.AddWithValue("id", job.MenuId);
            kind = (string)(await command.ExecuteScalarAsync(ct))!;
        }

        var files = new List<byte[]>();
        await using (var command = dataSource.CreateCommand("SELECT data FROM menu_files WHERE menu_id = @id ORDER BY idx"))
        {
            command.Parameters.AddWithValue("id", job.MenuId);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                files.Add((byte[])reader[0]);
            }
        }

        if (files.Count == 0)
        {
            throw new InputRejected("The uploaded file is no longer here. Please upload it again.");
        }

        var result = await processor.ProcessAsync(kind, files, language, stage => queue.ProgressAsync(job, stage, ct), ct);

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using (var clear = new NpgsqlCommand("DELETE FROM page_images WHERE menu_id = @id", connection, transaction))
        {
            clear.Parameters.AddWithValue("id", job.MenuId);
            await clear.ExecuteNonQueryAsync(ct);
        }

        foreach (var page in result.Pages)
        {
            await using var insert = new NpgsqlCommand("INSERT INTO page_images (menu_id, page, data) VALUES (@id, @page, @data)", connection, transaction);
            insert.Parameters.AddWithValue("id", job.MenuId);
            insert.Parameters.AddWithValue("page", page.Page);
            insert.Parameters.AddWithValue("data", page.Jpeg);
            await insert.ExecuteNonQueryAsync(ct);
        }

        await using (var update = new NpgsqlCommand(
            """
            UPDATE menus SET status = 'review', language = @lang, page_count = @pages, source_text = @source, extractor = @extractor, model = @extractor,
                neurons = @neurons, input_tokens = @in, output_tokens = @out, extraction_ms = @ms, draft = @draft, updated_at = now()
            WHERE id = @id
            """, connection, transaction))
        {
            update.Parameters.AddWithValue("id", job.MenuId);
            update.Parameters.AddWithValue("lang", result.Document.Language);
            update.Parameters.AddWithValue("pages", result.Pages.Count);
            update.Parameters.AddWithValue("source", result.SourceText);
            update.Parameters.AddWithValue("extractor", result.Extractor);
            update.Parameters.AddWithValue("neurons", result.Usage.Neurons);
            update.Parameters.AddWithValue("in", result.Usage.InputTokens);
            update.Parameters.AddWithValue("out", result.Usage.OutputTokens);
            update.Parameters.AddWithValue("ms", (int)result.Milliseconds);
            update.Parameters.Add(new NpgsqlParameter("draft", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(result.Document, MenuJson.Options) });
            await update.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
        if (result.Usage.Neurons > 0)
        {
            await usage.AddNeuronsAsync(result.Usage.Neurons, ct);
        }

        logger.LogInformation("Menu {Menu} read in {Ms} ms with {Extractor}: {Items} items, {Neurons} neurons", job.MenuId, result.Milliseconds, result.Extractor, result.Document.AllItems.Count(), result.Usage.Neurons);
    }

    private async Task TranslateAsync(ClaimedJob job, CancellationToken ct)
    {
        await queue.ProgressAsync(job, "translating", ct);
        MenuDocument draft;
        await using (var command = dataSource.CreateCommand("SELECT draft FROM menus WHERE id = @id"))
        {
            command.Parameters.AddWithValue("id", job.MenuId);
            draft = JsonSerializer.Deserialize<MenuDocument>((string)(await command.ExecuteScalarAsync(ct))!, MenuJson.Options)!;
        }

        var (translated, modelUsage) = await processor.TranslateAsync(draft, job.TargetLanguage ?? (draft.Language == "en" ? "ka" : "en"), ct);
        await using (var update = dataSource.CreateCommand("UPDATE menus SET draft = @draft, neurons = neurons + @n, updated_at = now() WHERE id = @id"))
        {
            update.Parameters.AddWithValue("id", job.MenuId);
            update.Parameters.AddWithValue("n", modelUsage.Neurons);
            update.Parameters.Add(new NpgsqlParameter("draft", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(translated, MenuJson.Options) });
            await update.ExecuteNonQueryAsync(ct);
        }

        await usage.AddNeuronsAsync(modelUsage.Neurons, ct);
    }
}
