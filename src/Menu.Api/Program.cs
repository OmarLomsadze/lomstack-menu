using System.Text.Json;
using System.Threading.RateLimiting;
using Menu.Api;
using Menu.Api.Public;
using Menu.Core.Data;
using Menu.Core.Model;
using Menu.Core.Publishing;
using Menu.Core.Queue;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;
using QRCoder;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 45 * 1024 * 1024);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 45 * 1024 * 1024);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Menu") ?? throw new InvalidOperationException("ConnectionStrings:Menu is required")));
builder.Services.AddSingleton(builder.Configuration.GetSection("Usage").Get<UsageOptions>() ?? new UsageOptions());
builder.Services.AddSingleton<UsageCounter>();
builder.Services.AddSingleton<JobQueue>();
builder.Services.AddSingleton<MenuStore>();
builder.Services.AddSignalR(o => o.MaximumReceiveMessageSize = 4096);
builder.Services.AddHostedService<ProgressRelay>();
builder.Services.AddHostedService<Housekeeping>();
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    options.AddPolicy("upload", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Limits:UploadsPerHour", 3), Window = TimeSpan.FromHours(1) }));
    options.AddPolicy("write", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("report", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
});

var app = builder.Build();
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        if (!HttpMethods.IsGet(context.Request.Method) && context.Request.Headers["X-Menu-Request"] != "1")
        {
            await Results.Problem(detail: "Missing request header.", statusCode: 400, title: "csrf").ExecuteAsync(context);
            return;
        }
    }

    await next();
});
app.UseRateLimiter();

var dataSource = app.Services.GetRequiredService<NpgsqlDataSource>();
await Migrator.MigrateAsync(dataSource, CancellationToken.None);
await Sample.SeedAsync(dataSource, app.Services.GetRequiredService<JobQueue>(), CancellationToken.None);

IResult Problem(string code, string message, int status) =>
    Results.Problem(detail: message, statusCode: status, title: code, extensions: new Dictionary<string, object?> { ["code"] = code });

app.MapGet("/health", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var command = db.CreateCommand("SELECT 1");
    await command.ExecuteScalarAsync(ct);
    return Results.Ok(new { status = "ok" });
});

app.MapGet("/api/usage", async (UsageCounter usage, CancellationToken ct) =>
{
    var today = await usage.TodayAsync(ct);
    return Results.Ok(new { today.Extractions, today.Translations, today.Neurons, today.ExtractionLimit, today.NeuronLimit, today.LimitReached, resetsAt = DateTime.UtcNow.Date.AddDays(1) });
});

app.MapGet("/api/model", async (NpgsqlDataSource db, IConfiguration config, CancellationToken ct) =>
{
    await using var command = db.CreateCommand(
        """
        SELECT count(*) FILTER (WHERE extractor IS NOT NULL),
               percentile_cont(0.5) WITHIN GROUP (ORDER BY neurons) FILTER (WHERE neurons > 0),
               percentile_cont(0.5) WITHIN GROUP (ORDER BY extraction_ms) FILTER (WHERE extraction_ms IS NOT NULL),
               count(*) FILTER (WHERE status = 'published' AND id <> '00000000-0000-7000-8000-00000000c0fe')
        FROM menus
        """);
    await using var reader = await command.ExecuteReaderAsync(ct);
    await reader.ReadAsync(ct);
    var configured = !string.IsNullOrWhiteSpace(config["Model:AccountId"]);
    return Results.Ok(new
    {
        model = configured ? config["Model:Model"] ?? "@cf/meta/llama-3.3-70b-instruct-fp8-fast" : "offline-heuristic",
        provider = configured ? "Cloudflare Workers AI" : "none (offline parser on our own server)",
        menusRead = reader.GetInt64(0),
        medianNeurons = reader.IsDBNull(1) ? (double?)null : reader.GetDouble(1),
        medianSeconds = reader.IsDBNull(2) ? (double?)null : Math.Round(reader.GetDouble(2) / 1000, 1),
        publishedByUsers = reader.GetInt64(3),
    });
});

app.MapPost("/api/menus", async (HttpRequest request, NpgsqlDataSource db, JobQueue queue, UsageCounter usage, CancellationToken ct) =>
{
    if (!request.HasFormContentType)
    {
        return Problem("bad_request", "Upload a PDF or photos.", 400);
    }

    var form = await request.ReadFormAsync(ct);
    var files = form.Files.GetFiles("files");
    if (files.Count == 0)
    {
        return Problem("no_file", "Choose a PDF or up to five photos.", 400);
    }

    var contents = new List<(string Type, byte[] Data)>();
    foreach (var file in files.Take(6))
    {
        if (file.Length > 10 * 1024 * 1024)
        {
            return Problem("too_large", $"{file.FileName} is larger than 10 MB.", 400);
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);
        var data = stream.ToArray();
        var type = Detect(data);
        if (type == "unknown")
        {
            return Problem("bad_type", $"{file.FileName} isn't a PDF, JPEG, PNG or WebP file.", 400);
        }

        contents.Add((type, data));
    }

    var isPdf = contents.Any(c => c.Type == "application/pdf");
    if (isPdf && contents.Count > 1)
    {
        return Problem("mixed", "Upload one PDF, or up to five photos, not both.", 400);
    }

    if (!isPdf && contents.Count > 5)
    {
        return Problem("too_many", "Upload at most five photos.", 400);
    }

    if (!await usage.TryReserveAsync("extract", ct))
    {
        return Problem("limit_reached", "Menu has read all the menus it can today. Please come back tomorrow.", 503);
    }

    var language = form["language"].ToString() is "en" or "ka" or "ru" ? form["language"].ToString() : "en";
    var id = Guid.CreateVersion7();
    var token = Tokens.NewEditToken();
    await using var connection = await db.OpenConnectionAsync(ct);
    await using var transaction = await connection.BeginTransactionAsync(ct);
    await using (var insert = new NpgsqlCommand("INSERT INTO menus (id, edit_token_hash, status, language, file_kind) VALUES (@id, @hash, 'processing', @lang, @kind)", connection, transaction))
    {
        insert.Parameters.AddWithValue("id", id);
        insert.Parameters.AddWithValue("hash", Tokens.Hash(token));
        insert.Parameters.AddWithValue("lang", language);
        insert.Parameters.AddWithValue("kind", isPdf ? "pdf" : "images");
        await insert.ExecuteNonQueryAsync(ct);
    }

    for (var i = 0; i < contents.Count; i++)
    {
        await using var file = new NpgsqlCommand("INSERT INTO menu_files (menu_id, idx, content_type, data) VALUES (@id, @idx, @type, @data)", connection, transaction);
        file.Parameters.AddWithValue("id", id);
        file.Parameters.AddWithValue("idx", i);
        file.Parameters.AddWithValue("type", contents[i].Type);
        file.Parameters.AddWithValue("data", contents[i].Data);
        await file.ExecuteNonQueryAsync(ct);
    }

    await queue.EnqueueAsync(connection, transaction, id, "extract", null, ct);
    await transaction.CommitAsync(ct);
    return Results.Ok(new { id, editToken = token });
}).RequireRateLimiting("upload").DisableAntiforgery();

app.MapGet("/api/menus/{id:guid}", async (Guid id, HttpRequest request, MenuStore store, CancellationToken ct) =>
    await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct) is { } menu
        ? Results.Ok(await Dto.ForOwnerAsync(menu, store, ct))
        : Results.NotFound());

app.MapGet("/api/sample", async (MenuStore store, CancellationToken ct) =>
    await store.GetAsync(Sample.Id, ct) is { } menu ? Results.Ok(await Dto.ForOwnerAsync(menu, store, ct)) : Results.NotFound());

app.MapGet("/api/menus/{id:guid}/pages/{page:int}", async (Guid id, int page, HttpRequest request, MenuStore store, CancellationToken ct) =>
{
    if (id != Sample.Id && await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct) is null)
    {
        return Results.NotFound();
    }

    return await store.PageImageAsync(id, page, ct) is { } image ? Results.File(image, "image/jpeg") : Results.NotFound();
});

app.MapPut("/api/menus/{id:guid}/draft", async (Guid id, MenuDocument draft, HttpRequest request, MenuStore store, CancellationToken ct) =>
{
    var menu = await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct);
    if (menu is null || menu.Draft is null || menu.Status is "processing" or "failed" or "taken_down")
    {
        return Results.NotFound();
    }

    var updated = OwnerEdits.Apply(draft, menu.Draft, menu.SourceText ?? "");
    updated.Name = string.IsNullOrWhiteSpace(draft.Name) ? menu.Draft.Name : Menu.Core.Extraction.SourceCheck.Clean(draft.Name, 80);
    if (draft.TranslationStatus == "reviewed" && menu.Draft.TranslationLanguage is not null)
    {
        updated.TranslationStatus = "reviewed";
    }

    await store.SaveDraftAsync(id, updated, ct);
    return Results.Ok(await Dto.ForOwnerAsync(menu with { Draft = updated }, store, ct));
}).RequireRateLimiting("write");

app.MapPost("/api/menus/{id:guid}/translate", async (Guid id, TranslateRequest body, HttpRequest request, MenuStore store, NpgsqlDataSource db, JobQueue queue, UsageCounter usage, IConfiguration config, CancellationToken ct) =>
{
    var menu = await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct);
    if (menu?.Draft is null || menu.Status is "processing" or "failed" or "taken_down")
    {
        return Results.NotFound();
    }

    if (string.IsNullOrWhiteSpace(config["Model:AccountId"]))
    {
        return Problem("no_model", "Translation needs the AI model, which isn't switched on for this server.", 409);
    }

    var target = body.Language is "en" or "ka" or "ru" && body.Language != menu.Draft.Language ? body.Language : null;
    if (target is null)
    {
        return Problem("bad_language", "Choose a different language from the menu's own.", 400);
    }

    if (!await usage.TryReserveAsync("translate", ct))
    {
        return Problem("limit_reached", "Today's AI allowance has run out. Please come back tomorrow.", 503);
    }

    await using var connection = await db.OpenConnectionAsync(ct);
    await queue.EnqueueAsync(connection, null, id, "translate", target, ct);
    return Results.Accepted();
}).RequireRateLimiting("write");

app.MapPost("/api/menus/{id:guid}/publish", async (Guid id, PublishRequest body, HttpRequest request, MenuStore store, CancellationToken ct) =>
{
    var menu = await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct);
    if (menu?.Draft is null || menu.Status is not ("review" or "published"))
    {
        return Results.NotFound();
    }

    if (!body.Confirmed)
    {
        return Problem("not_confirmed", "Confirm that you have checked every line before publishing.", 400);
    }

    var slug = (body.Slug ?? "").Trim().ToLowerInvariant();
    if (OwnerEdits.SlugError(slug) is { } slugError)
    {
        return Problem("bad_slug", slugError, 400);
    }

    var name = Menu.Core.Extraction.SourceCheck.Clean(body.Name, 80);
    if (name.Length < 2)
    {
        return Problem("bad_name", "Enter the venue's name.", 400);
    }

    var theme = Themes.Get(body.Theme);
    var accent = Colors.TryParse(body.Accent, out _) ? body.Accent! : theme.DefaultAccent;
    try
    {
        await store.PublishAsync(id, slug, theme.Key, accent, OwnerEdits.ForPublishing(menu.Draft, name), ct);
    }
    catch (SlugTakenException)
    {
        return Problem("slug_taken", "That address is taken. Choose another.", 409);
    }

    return Results.Ok(new { url = $"m/{slug}" });
}).RequireRateLimiting("write");

app.MapPost("/api/menus/{id:guid}/unpublish", async (Guid id, HttpRequest request, MenuStore store, CancellationToken ct) =>
{
    if (await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct) is not { Status: "published" })
    {
        return Results.NotFound();
    }

    await store.ExecuteAsync("UPDATE menus SET status = 'review', published = NULL, slug = NULL, published_at = NULL, updated_at = now() WHERE id = @id", id, ct);
    return Results.NoContent();
}).RequireRateLimiting("write");

app.MapDelete("/api/menus/{id:guid}", async (Guid id, HttpRequest request, MenuStore store, CancellationToken ct) =>
{
    if (id == Sample.Id || await store.GetByTokenAsync(id, request.Headers["X-Edit-Token"], ct) is null)
    {
        return Results.NotFound();
    }

    await store.ExecuteAsync("DELETE FROM menus WHERE id = @id", id, ct);
    return Results.NoContent();
}).RequireRateLimiting("write");

app.MapGet("/api/colors/check", (string accent, string theme) =>
{
    var t = Themes.Get(theme);
    var corrected = Colors.CorrectForContrast(Colors.CorrectForContrast(accent, t.Background), t.Surface);
    return Results.Ok(new { requested = accent, used = corrected, changed = !string.Equals(corrected, accent, StringComparison.OrdinalIgnoreCase), contrast = Math.Round(Colors.Contrast(corrected, t.Background), 2) });
});

app.MapGet("/api/themes", () => Results.Ok(Themes.All));

app.MapPost("/api/reports", async (ReportRequest body, NpgsqlDataSource db, MenuStore store, CancellationToken ct) =>
{
    if (await store.GetBySlugAsync((body.Slug ?? "").ToLowerInvariant(), ct) is not { } menu)
    {
        return Results.NotFound();
    }

    var reason = body.Reason is "wrong" or "offensive" or "impersonation" or "unsafe" or "other" ? body.Reason : "other";
    await using var command = db.CreateCommand("INSERT INTO reports (id, menu_id, reason, details) VALUES (@id, @menu, @reason, @details)");
    command.Parameters.AddWithValue("id", Guid.CreateVersion7());
    command.Parameters.AddWithValue("menu", menu.Id);
    command.Parameters.AddWithValue("reason", reason);
    command.Parameters.AddWithValue("details", Menu.Core.Extraction.SourceCheck.Clean(body.Details, 1000));
    await command.ExecuteNonQueryAsync(ct);
    return Results.Ok(new { received = true });
}).RequireRateLimiting("report");

var admin = app.MapGroup("/api/admin").AddEndpointFilter(async (context, next) =>
{
    var expected = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Admin:Token"];
    var given = context.HttpContext.Request.Headers["X-Admin-Token"].ToString();
    if (string.IsNullOrEmpty(expected) || expected.Length < 24 || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        System.Text.Encoding.UTF8.GetBytes(expected), System.Text.Encoding.UTF8.GetBytes(given)))
    {
        return Results.NotFound();
    }

    return await next(context);
});

admin.MapGet("/reports", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var command = db.CreateCommand("SELECT r.id, m.slug, r.reason, r.details, r.created_at FROM reports r JOIN menus m ON m.id = r.menu_id WHERE r.resolved_at IS NULL ORDER BY r.created_at");
    await using var reader = await command.ExecuteReaderAsync(ct);
    var list = new List<object>();
    while (await reader.ReadAsync(ct))
    {
        list.Add(new { id = reader.GetGuid(0), slug = reader.IsDBNull(1) ? null : reader.GetString(1), reason = reader.GetString(2), details = reader.GetString(3), at = reader.GetFieldValue<DateTimeOffset>(4) });
    }

    return Results.Ok(list);
});

admin.MapPost("/menus/{slug}/takedown", async (string slug, TakedownRequest body, NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var command = db.CreateCommand(
        """
        UPDATE menus SET status = 'taken_down', taken_down_reason = @reason, updated_at = now() WHERE slug = @slug;
        UPDATE reports SET resolved_at = now() WHERE menu_id IN (SELECT id FROM menus WHERE slug = @slug) AND resolved_at IS NULL;
        """);
    command.Parameters.AddWithValue("slug", slug);
    command.Parameters.AddWithValue("reason", Menu.Core.Extraction.SourceCheck.Clean(body.Reason, 300));
    await command.ExecuteNonQueryAsync(ct);
    return Results.NoContent();
});

app.MapGet("/m/{slug}", async (string slug, string? lang, HttpContext context, MenuStore store, CancellationToken ct) =>
{
    var menu = await store.GetBySlugAsync(slug.ToLowerInvariant(), ct);
    if (menu is null || menu.Status != "published" || menu.Published is null)
    {
        var gone = menu?.Status == "taken_down";
        context.Response.StatusCode = gone ? 410 : 404;
        context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'";
        return Results.Content($"<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Menu not found</title><body style=\"font:16px system-ui;max-width:36rem;margin:3rem auto;padding:0 1rem\"><h1>{(gone ? "This menu was removed" : "Menu not found")}</h1><p><a href=\"../\">LomStack Menu</a></p></body></html>", "text/html; charset=utf-8");
    }

    var translated = lang is not null && lang == menu.Published.TranslationLanguage;
    var (html, styleHash) = MenuPage.Render(menu.Published, menu.Slug!, menu.Theme, menu.Accent, translated, menu.PublishedAt ?? menu.CreatedAt);
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy = $"default-src 'none'; style-src 'sha256-{styleHash}'; img-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
    headers.CacheControl = "public, max-age=300";
    headers["X-Robots-Tag"] = "noindex, nofollow";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Content-Type-Options"] = "nosniff";
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/m/{slug}/qr.svg", async (string slug, HttpContext context, MenuStore store, IConfiguration config, CancellationToken ct) =>
{
    var menu = await store.GetBySlugAsync(slug.ToLowerInvariant(), ct);
    if (menu is not { Status: "published" })
    {
        return Results.NotFound();
    }

    var url = $"{(config["PublicBaseUrl"] ?? "https://lomstack.com/menu").TrimEnd('/')}/m/{menu.Slug}";
    using var generator = new QRCodeGenerator();
    using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
    var svg = new SvgQRCode(data).GetGraphic(10);
    context.Response.Headers.ContentDisposition = $"inline; filename=\"menu-{menu.Slug}-qr.svg\"";
    context.Response.Headers.CacheControl = "public, max-age=3600";
    return Results.Content(svg, "image/svg+xml");
});

app.MapHub<ProgressHub>("/hubs/menus");
app.Run();

static string Detect(byte[] data)
{
    if (data.Length > 4 && data[0] == '%' && data[1] == 'P' && data[2] == 'D' && data[3] == 'F') return "application/pdf";
    if (data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "image/jpeg";
    if (data.Length > 8 && data[0] == 0x89 && data[1] == 'P' && data[2] == 'N' && data[3] == 'G') return "image/png";
    if (data.Length > 12 && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P') return "image/webp";
    return "unknown";
}

public sealed record TranslateRequest(string? Language);
public sealed record PublishRequest(string? Name, string? Slug, string? Theme, string? Accent, bool Confirmed);
public sealed record ReportRequest(string? Slug, string? Reason, string? Details);
public sealed record TakedownRequest(string? Reason);

public partial class Program;
