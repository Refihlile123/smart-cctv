using CctvPhase1.Data;
using CctvSimulator.Configuration;
using CctvSimulator.Seeding;
using CctvSimulator.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

Console.WriteLine($"Environment = {builder.Environment.EnvironmentName}");

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddUserSecrets<Program>(optional: true)   
    .AddEnvironmentVariables(prefix: "CCTV_")  
    .AddCommandLine(args);

builder.Services.Configure<SimulatorOptions>(builder.Configuration.GetSection(SimulatorOptions.SectionName));

builder.Services.AddDbContextFactory<CctvPhase1DbContext>((sp, options) =>
{
    var simulatorOptions = sp.GetRequiredService<IOptions<SimulatorOptions>>().Value;

    options
        .UseNpgsql(simulatorOptions.ConnectionString, npgsql =>
            npgsql.EnableRetryOnFailure(
                maxRetryCount: simulatorOptions.MaxDbRetryAttempts,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorCodesToAdd: null));
        
});

builder.Services.AddSingleton<IScenarioLoader, ScenarioLoader>();
builder.Services.AddSingleton<ISimulatorDbWriter, SimulatorDbWriter>();
builder.Services.AddSingleton<ISimulationClockFactory, SimulationClockFactory>();
builder.Services.AddSingleton<DetectionIngestionRunner>();
builder.Services.AddSingleton<ISeeder, Seeder>();

using var host = builder.Build();

var positionalArgs = args.Where(a => !a.StartsWith("--")).ToArray();

if (positionalArgs.Length == 0)
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run -- seed [path-to-seed-file.json]   (defaults to Seeding/seed_data.json)");
    Console.WriteLine("  dotnet run -- <scenario-file.json>");
    Console.WriteLine();
    Console.WriteLine("Connection string comes from appsettings.json, user secrets, or CCTV_ environment variables — not the command line.");
    return;
}

var options = host.Services.GetRequiredService<IOptions<SimulatorOptions>>().Value;


if (string.IsNullOrWhiteSpace(options.ConnectionString))
{
    Console.WriteLine("No connection string configured. Set Simulator:ConnectionString via user secrets, appsettings, or CCTV_SIMULATOR__CONNECTIONSTRING.");
    return;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

if (positionalArgs[0] == "seed")
{
    var seedPath = positionalArgs.Length > 1
        ? positionalArgs[1]
        : Path.Combine(AppContext.BaseDirectory, "Seeding", "seed_data.json");

    var seeder = host.Services.GetRequiredService<ISeeder>();
    await seeder.SeedAsync(seedPath, cts.Token);
    return;
}


var scenarioLoader = host.Services.GetRequiredService<IScenarioLoader>();
var clockFactory = host.Services.GetRequiredService<ISimulationClockFactory>();
var runner = host.Services.GetRequiredService<DetectionIngestionRunner>();
var sourceLogger = host.Services.GetRequiredService<ILogger<ScenarioDetectionSource>>();


var scenarioPath = Path.IsPathRooted(positionalArgs[0])
    ? positionalArgs[0]
    : Path.Combine(AppContext.BaseDirectory, positionalArgs[0]);

var scenario = scenarioLoader.LoadFromFile(scenarioPath);
var source = new ScenarioDetectionSource(scenario, clockFactory, sourceLogger);
await runner.RunAsync(source, cts.Token);

