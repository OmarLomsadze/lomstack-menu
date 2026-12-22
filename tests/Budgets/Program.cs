using System.Diagnostics;
using System.Text.Json;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

if (args.Length > 0 && args[0] == "install")
{
    return Microsoft.Playwright.Program.Main(["install", .. args[1..], "chromium"]);
}

var options = Options.Parse(args);
var budgets = new Budgets();
var config = File.Exists(options.Config)
    ? JsonSerializer.Deserialize<BudgetConfig>(await File.ReadAllTextAsync(options.Config), new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new BudgetConfig()
    : new BudgetConfig();
var pages = options.Pages.Count > 0 ? options.Pages : config.Pages;
var baseUrl = options.BaseOverride ?? config.Base;

using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });

string? storageState = null;
if (config.Setup.Count > 0)
{
    await using var setupContext = await browser.NewContextAsync();
    foreach (var step in config.Setup)
    {
        var setupResponse = await setupContext.APIRequest.FetchAsync(baseUrl.TrimEnd('/') + step.Path, new() { Method = step.Method, Headers = step.Headers });
        if (!setupResponse.Ok)
        {
            Console.WriteLine($"Setup {step.Method} {step.Path} answered {setupResponse.Status}");
            return 2;
        }
    }

    storageState = await setupContext.StorageStateAsync();
}

var results = new List<PageResult>();
foreach (var path in pages)
{
    results.Add(await MeasurePageAsync(browser, baseUrl, path, options.Interaction, storageState));
}

var api = await MeasureApiAsync(baseUrl, options.ApiPaths.Count > 0 ? options.ApiPaths : config.Api, config.Setup);

var summary = new
{
    measuredAt = DateTimeOffset.UtcNow,
    baseUrl = baseUrl,
    conditions = "Chromium headless, 412x915 phone viewport, CDP throttling: 150 ms RTT, 1.6 Mbps down, 750 Kbps up, 4x CPU slowdown. INP is lab: the slowest event during a scripted tap and typing sequence.",
    budgets,
    pages = results,
    api,
};

var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
if (options.Out is not null)
{
    await File.WriteAllTextAsync(options.Out, json);
}

Console.WriteLine($"{"Page",-48} {"axe",4} {"LCP ms",8} {"CLS",6} {"INP ms",7}");
foreach (var r in results)
{
    Console.WriteLine($"{r.Path,-48} {r.AxeViolations,4} {r.LcpMs,8:0} {r.Cls,6:0.000} {r.InpMs,7:0}{(r.Misses.Count > 0 ? "  MISS: " + string.Join(", ", r.Misses) : string.Empty)}");
    foreach (var v in r.Violations)
    {
        Console.WriteLine($"    axe {v}");
    }
}

foreach (var a in api)
{
    Console.WriteLine($"API {a.Path,-52} p50 {a.P50Ms,6:0.0} ms  p95 {a.P95Ms,6:0.0} ms  ({a.Samples} requests{(a.Failures > 0 ? $", {a.Failures} not 2xx" : string.Empty)}){(a.P95Ms > budgets.ApiP95Ms || a.Failures > 0 ? "  MISS" : string.Empty)}");
}

var missed = results.Any(r => r.Misses.Count > 0) || api.Any(a => a.P95Ms > budgets.ApiP95Ms || a.Failures > 0);
Console.WriteLine(missed ? "Budgets: MISSED" : "Budgets: all held");
return missed ? 1 : 0;

async Task<PageResult> MeasurePageAsync(IBrowser browser, string baseUrl, string path, bool interact, string? storageState)
{
    await using var context = await browser.NewContextAsync(new()
    {
        ViewportSize = new() { Width = 412, Height = 915 },
        IsMobile = true,
        HasTouch = true,
        DeviceScaleFactor = 2.625f,
        ReducedMotion = ReducedMotion.NoPreference,
        StorageState = storageState,
    });
    await context.AddInitScriptAsync(Scripts.Observe);
    var page = await context.NewPageAsync();
    page.Console += (_, message) => { if (message.Type == "error") Console.WriteLine($"    console {path}: {message.Text}"); };
    page.PageError += (_, error) => Console.WriteLine($"    page error {path}: {error}");
    var cdp = await context.NewCDPSessionAsync(page);
    await cdp.SendAsync("Network.enable");
    await cdp.SendAsync("Network.emulateNetworkConditions", new() { ["offline"] = false, ["latency"] = 150, ["downloadThroughput"] = 1_600_000 / 8, ["uploadThroughput"] = 750_000 / 8 });
    await cdp.SendAsync("Emulation.setCPUThrottlingRate", new() { ["rate"] = 4 });

    await page.GotoAsync(baseUrl.TrimEnd('/') + path, new() { WaitUntil = WaitUntilState.NetworkIdle, Timeout = 60_000 });
    await page.WaitForTimeoutAsync(1500);

    if (interact)
    {
        try
        {
            await InteractAsync(page);
        }
        catch (Exception ex) when (ex is TimeoutException or PlaywrightException)
        {
            Console.WriteLine($"    interaction skipped on {path}: {ex.Message.Split('\n')[0]}");
        }
    }

    await page.WaitForTimeoutAsync(500);
    var metrics = await page.EvaluateAsync<Probe>(Scripts.Collect);
    if (options.Shots is not null)
    {
        Directory.CreateDirectory(options.Shots);
        var name = path.Trim('/').Replace('/', '_');
        await page.ScreenshotAsync(new() { Path = Path.Combine(options.Shots, (name.Length == 0 ? "home" : name) + ".png"), FullPage = true });
    }

    await cdp.SendAsync("Emulation.setCPUThrottlingRate", new() { ["rate"] = 1 });

    var details = page.Locator("details");
    for (var i = 0; i < await details.CountAsync(); i++)
    {
        await details.Nth(i).EvaluateAsync("d => d.open = true");
    }

    var axe = await page.RunAxe(new AxeRunOptions
    {
        RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] },
    });

    var misses = new List<string>();
    if (axe.Violations.Length > budgets.AxeViolations) misses.Add("axe");
    if (metrics.Lcp > budgets.LcpMs) misses.Add("LCP");
    if (metrics.Cls > budgets.Cls) misses.Add("CLS");
    if (metrics.Inp > budgets.InpMs) misses.Add("INP");

    return new PageResult(
        path,
        axe.Violations.Length,
        axe.Violations.Select(v => $"{v.Id} ({v.Nodes.Length}): {v.Help}").ToList(),
        Math.Round(metrics.Lcp ?? 0),
        Math.Round(metrics.Cls ?? 0, 3),
        Math.Round(metrics.Inp ?? 0),
        misses);
}

static async Task InteractAsync(IPage page)
{
    var input = page.Locator("main input:not([disabled]):not([type=checkbox]):not([type=radio]):not([type=date]):not([type=time]):not([type=number]):not([type=file]):not([type=color]):not([readonly]):visible").First;
    if (await input.CountAsync() > 0)
    {
        var original = await input.InputValueAsync();
        await input.TapAsync(new() { Timeout = 5000 });
        await input.PressSequentiallyAsync("example", new() { Delay = 40 });
        await input.FillAsync(original);
    }

    var summaryToggle = page.Locator("summary:visible").First;
    if (await summaryToggle.CountAsync() > 0)
    {
        await summaryToggle.TapAsync(new() { Timeout = 5000 });
    }
    else
    {
        var link = page.Locator("main a").First;
        if (await link.CountAsync() > 0)
        {
            await link.FocusAsync();
        }
    }
}

static async Task<List<ApiResult>> MeasureApiAsync(string baseUrl, IEnumerable<string> paths, List<SetupStep> setup)
{
    using var handler = new HttpClientHandler { CookieContainer = new System.Net.CookieContainer(), UseCookies = true };
    using var http = new HttpClient(handler);
    var root = baseUrl.TrimEnd('/');
    foreach (var step in setup)
    {
        using var request = new HttpRequestMessage(new HttpMethod(step.Method), root + step.Path);
        foreach (var (key, value) in step.Headers)
        {
            request.Headers.TryAddWithoutValidation(key, value);
        }

        (await http.SendAsync(request)).Dispose();
    }

    var results = new List<ApiResult>();
    foreach (var path in paths)
    {
        for (var i = 0; i < 5; i++)
        {
            (await http.GetAsync(root + path)).Dispose();
        }

        var failures = 0;
        var samples = new List<double>();
        for (var i = 0; i < 100; i++)
        {
            var clock = Stopwatch.StartNew();
            using var response = await http.GetAsync(root + path);
            await response.Content.ReadAsByteArrayAsync();
            samples.Add(clock.Elapsed.TotalMilliseconds);
            if (!response.IsSuccessStatusCode)
            {
                failures++;
            }

            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                break;
            }
        }

        samples.Sort();
        results.Add(new ApiResult(path, samples.Count, Math.Round(Percentile(samples, 0.5), 1), Math.Round(Percentile(samples, 0.95), 1), failures));
    }

    return results;
}

static double Percentile(List<double> sorted, double p)
{
    if (sorted.Count == 0) return 0;
    var index = (int)Math.Ceiling(p * sorted.Count) - 1;
    return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
}

sealed record Budgets
{
    public int AxeViolations { get; init; } = 0;
    public double LcpMs { get; init; } = 2500;
    public double InpMs { get; init; } = 200;
    public double Cls { get; init; } = 0.1;
    public double ApiP95Ms { get; init; } = 300;
}

sealed record PageResult(string Path, int AxeViolations, List<string> Violations, double LcpMs, double Cls, double InpMs, List<string> Misses);

sealed class BudgetConfig
{
    public string Base { get; set; } = "http://localhost:8080";
    public List<string> Pages { get; set; } = ["/"];
    public List<string> Api { get; set; } = ["/health"];
    public List<SetupStep> Setup { get; set; } = [];
}

sealed class SetupStep
{
    public string Method { get; set; } = "GET";
    public string Path { get; set; } = "/";
    public Dictionary<string, string> Headers { get; set; } = [];
}

sealed record ApiResult(string Path, int Samples, double P50Ms, double P95Ms, int Failures);

sealed class Probe
{
    public double? Lcp { get; set; }
    public double? Cls { get; set; }
    public double? Inp { get; set; }
}

sealed class Options
{
    public string? BaseOverride { get; private set; }
    public string? Out { get; private set; }
    public string? Shots { get; private set; }
    public string Config { get; private set; } = "budgets.config.json";
    public bool Interaction { get; private set; } = true;
    public List<string> Pages { get; } = [];
    public List<string> ApiPaths { get; } = [];

    public static Options Parse(string[] args)
    {
        var o = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--base": o.BaseOverride = args[++i]; break;
                case "--out": o.Out = args[++i]; break;
                case "--shots": o.Shots = args[++i]; break;
                case "--config": o.Config = args[++i]; break;
                case "--page": o.Pages.Add(args[++i]); break;
                case "--api": o.ApiPaths.Add(args[++i]); break;
                case "--no-interaction": o.Interaction = false; break;
            }
        }

        return o;
    }
}

static class Scripts
{
    public const string Observe = """
        (() => {
          const m = { lcp: null, cls: 0, inp: 0 };
          Object.defineProperty(window, '__budgets', { value: m });
          const watch = (type, fn, extra) => { try { new PerformanceObserver((l) => l.getEntries().forEach(fn)).observe({ type, buffered: true, ...(extra || {}) }); } catch (e) {} };
          watch('largest-contentful-paint', (e) => { m.lcp = e.renderTime || e.loadTime || e.startTime; });
          watch('layout-shift', (e) => { if (!e.hadRecentInput) m.cls += e.value; });
          watch('event', (e) => { if (e.interactionId) m.inp = Math.max(m.inp, e.duration); }, { durationThreshold: 16 });
          watch('first-input', (e) => { m.inp = Math.max(m.inp, e.duration); });
        })();
        """;

    public const string Collect = "() => window.__budgets";
}
