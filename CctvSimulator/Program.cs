using CctvSimulator.Configuration;
using CctvSimulator.Data;
using CctvSimulator.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

builder.Services.AddDbContextFactory<CctvSimulatorDbContext>((sp, options) =>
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
builder.Services.AddSingleton<ScenarioRunner>();

using var host = builder.Build();

var scenarioFileArg = args.FirstOrDefault(a => !a.StartsWith("--"));
if (scenarioFileArg is null)
{
    Console.WriteLine("Usage: dotnet run -- <scenario-file.json>");
    Console.WriteLine("Connection string comes from appsettings.json, user secrets, or CCTV_ environment variables — not the command line.");
    return;
}

var options = host.Services.GetRequiredService<IOptions<SimulatorOptions>>().Value;


if (string.IsNullOrWhiteSpace(options.ConnectionString))
{
    Console.WriteLine("No connection string configured. Set Simulator:ConnectionString via user secrets, appsettings, or CCTV_SIMULATOR__CONNECTIONSTRING.");
    return;
}

var scenarioLoader = host.Services.GetRequiredService<IScenarioLoader>();
var runner = host.Services.GetRequiredService<ScenarioRunner>();

var scenarioPath = Path.IsPathRooted(scenarioFileArg)
    ? scenarioFileArg
    : Path.Combine(AppContext.BaseDirectory, scenarioFileArg);

var scenario = scenarioLoader.LoadFromFile(scenarioPath);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

await runner.RunAsync(scenario, cts.Token);
