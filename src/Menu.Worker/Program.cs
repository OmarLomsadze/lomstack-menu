using Menu.Core.Data;
using Menu.Core.Queue;
using Menu.Worker;
using Menu.Worker.Pipeline;
using Npgsql;

var builder = Host.CreateApplicationBuilder(args);
var modelOptions = builder.Configuration.GetSection("Model").Get<ModelOptions>() ?? new ModelOptions();
builder.Services.AddSingleton(modelOptions);
builder.Services.AddSingleton<DocumentReader>();
if (modelOptions.Configured)
{
    builder.Services.AddHttpClient<IMenuModel, WorkersAiModel>(client => client.Timeout = TimeSpan.FromSeconds(90));
}
else
{
    builder.Services.AddSingleton<IMenuModel, OfflineParser>();
}

builder.Services.AddSingleton<MenuProcessor>();

if (args.Length > 0 && args[0] == "score")
{
    var scoreHost = builder.Build();
    return await TestSetScorer.RunAsync(scoreHost.Services, args[1..]);
}

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Menu")
    ?? throw new InvalidOperationException("ConnectionStrings:Menu is required")));
builder.Services.AddKeyedSingleton("lock", (_, _) => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("JobsLock")
    ?? throw new InvalidOperationException("ConnectionStrings:JobsLock is required")));
builder.Services.AddSingleton(builder.Configuration.GetSection("Usage").Get<UsageOptions>() ?? new UsageOptions());
builder.Services.AddSingleton<UsageCounter>();
builder.Services.AddSingleton<JobQueue>();
builder.Services.AddSingleton(sp => new HeavyJobLock(sp.GetRequiredKeyedService<NpgsqlDataSource>("lock")));
builder.Services.AddHostedService<MenuWorker>();

var host = builder.Build();
await Migrator.MigrateAsync(host.Services.GetRequiredService<NpgsqlDataSource>(), CancellationToken.None);
host.Services.GetRequiredService<ILogger<Program>>().LogInformation("Menu reader using {Model}", host.Services.GetRequiredService<IMenuModel>().Name);
await host.RunAsync();
return 0;
