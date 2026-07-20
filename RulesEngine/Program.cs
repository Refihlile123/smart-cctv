using CctvPhase1.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RulesEngine.Configuration;
using RulesEngine.Services;
using Microsoft.Extensions.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables(prefix: "CCTV_");

builder.Services.Configure<RulesEngineOptions>(builder.Configuration.GetSection(RulesEngineOptions.SectionName));

builder.Services.AddDbContextFactory<CctvPhase1DbContext>((sp, options) =>
{
    var rulesOptions = sp.GetRequiredService<IOptions<RulesEngineOptions>>().Value;

    options.UseNpgsql(rulesOptions.ConnectionString, npgsql =>
        npgsql.EnableRetryOnFailure(
            maxRetryCount: rulesOptions.MaxDbRetryAttempts,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null));
});

builder.Services.AddSingleton<IRuleEvaluator, RuleEvaluator>();
builder.Services.AddSingleton<IDetectionProcessor, DetectionProcessor>();
builder.Services.AddSingleton<IHealthLogProcessor, HealthLogProcessor>();
builder.Services.AddSingleton<IRulesProcessor, RulesProcessor>();

using var host = builder.Build();

var options = host.Services.GetRequiredService<IOptions<RulesEngineOptions>>().Value;
if (string.IsNullOrWhiteSpace(options.ConnectionString))
{
    Console.WriteLine("No connection string configured. Set RulesEngine:ConnectionString via user secrets, appsettings, or CCTV_RULESENGINE__CONNECTIONSTRING.");
    return;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

var processor = host.Services.GetRequiredService<IRulesProcessor>();

Console.WriteLine("Processing pending camera health events...");
var healthCount = await processor.ProcessPendingHealthLogsAsync(cts.Token);
Console.WriteLine($"  {healthCount} alert(s) raised from health events.");

Console.WriteLine("Processing pending detections...");
var detectionCount = await processor.ProcessPendingDetectionsAsync(cts.Token);
Console.WriteLine($"  {detectionCount} event(s) logged.");

Console.WriteLine("Done.");
