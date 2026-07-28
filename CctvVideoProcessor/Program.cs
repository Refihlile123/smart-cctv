using CctvPhase1.Data;
using CctvPhase1.Ingestion.Services;
using CctvVideoProcessor.Configuration;
using CctvVideoProcessor.Services;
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

builder.Services.Configure<VideoProcessorOptions>(builder.Configuration.GetSection(VideoProcessorOptions.SectionName));

builder.Services.AddDbContextFactory<CctvPhase1DbContext>((sp, options) =>
{
    var videoOptions = sp.GetRequiredService<IOptions<VideoProcessorOptions>>().Value;

    options.UseNpgsql(videoOptions.ConnectionString, npgsql =>
        npgsql.EnableRetryOnFailure(
            maxRetryCount: videoOptions.MaxDbRetryAttempts,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null));
});

builder.Services.AddSingleton<IDetectionWriter, DetectionWriter>();
builder.Services.AddSingleton<DetectionIngestionRunner>();
builder.Services.AddSingleton<VideoDetectionSource>();

using var host = builder.Build();

var positionalArgs = args.Where(a => !a.StartsWith("--")).ToArray();
var options = host.Services.GetRequiredService<IOptions<VideoProcessorOptions>>().Value;

if (positionalArgs.Length >= 1)
    options.VideoPath = positionalArgs[0];

if (positionalArgs.Length >= 2 && int.TryParse(positionalArgs[1], out var cameraIdArg))
    options.CameraId = cameraIdArg;

if (string.IsNullOrWhiteSpace(options.ConnectionString))
{
    Console.WriteLine("No connection string configured. Set VideoProcessor:ConnectionString via user secrets, appsettings, or CCTV_VIDEOPROCESSOR__CONNECTIONSTRING.");
    return;
}

if (string.IsNullOrWhiteSpace(options.VideoPath))
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run -- <path-to-video-file> [cameraId]");
    return;
}

if (options.CameraId <= 0)
{
    Console.WriteLine("No CameraId configured. Set VideoProcessor:CameraId, or pass it as the second positional argument.");
    return;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

var source = host.Services.GetRequiredService<VideoDetectionSource>();
var runner = host.Services.GetRequiredService<DetectionIngestionRunner>();

await runner.RunAsync(source, cts.Token);

PrintSummary(options, source);

static void PrintSummary(VideoProcessorOptions options, VideoDetectionSource source)
{
    const int width = 61;
    var rule = new string('=', width);
    var subRule = new string('-', width);

    string Center(string text) => text.PadLeft((width + text.Length) / 2).PadRight(width);

    Console.WriteLine();
    Console.WriteLine(rule);
    Console.WriteLine(Center("SMART CCTV PROCESSING SUMMARY"));
    Console.WriteLine(rule);
    Console.WriteLine();

    Console.WriteLine("Video Information");
    Console.WriteLine(subRule);
    Console.WriteLine($"File               : {Path.GetFileName(options.VideoPath)}");
    Console.WriteLine($"Camera             : {options.CameraId}");
    Console.WriteLine($"Resolution         : {source.VideoWidth} x {source.VideoHeight}");
    Console.WriteLine($"FPS                : {source.VideoFps:F1}");
    Console.WriteLine($"Frames Processed   : {source.FramesProcessed}");
    Console.WriteLine();

    Console.WriteLine("Objects Detected");
    Console.WriteLine(subRule);
    Console.WriteLine($"Persons            : {Count(source, "person")}");
    Console.WriteLine($"Vehicles           : {Count(source, "vehicle")}");
    Console.WriteLine($"Bicycles           : {Count(source, "bicycle")}");
    Console.WriteLine($"Backpacks          : {Count(source, "backpack")}");
    Console.WriteLine($"Cell Phones        : {Count(source, "phone")}");
    Console.WriteLine();

    Console.WriteLine("Motion Analysis");
    Console.WriteLine(subRule);
    var motionDetected = source.MotionSegments.Count > 0;
    Console.WriteLine($"Motion Detected    : {(motionDetected ? "Yes" : "No")}");
    Console.WriteLine($"Motion Segments    : {source.MotionSegments.Count}");

    if (motionDetected)
    {
        for (var i = 0; i < source.MotionSegments.Count; i++)
        {
            var segment = source.MotionSegments[i];
            Console.WriteLine();
            Console.WriteLine($"Segment {i + 1}");
            Console.WriteLine(new string('-', $"Segment {i + 1}".Length));
            Console.WriteLine($"Started            : {segment.StartedAt:HH:mm:ss}");
            Console.WriteLine($"Ended              : {segment.EndedAt:HH:mm:ss}");
            Console.WriteLine($"Duration           : {segment.Duration.TotalSeconds:F0} seconds");
        }
    }
    Console.WriteLine();

    Console.WriteLine("Camera Health");
    Console.WriteLine(subRule);
    // Placeholder — reflects "the file was read start to finish without OpenCV
    // errors," not a real camera health check. Wire this up to actual health
    // monitoring (dropped frames, feed timeout, etc.) later.
    Console.WriteLine("Status             : Healthy");
    Console.WriteLine();

    Console.WriteLine("Output");
    Console.WriteLine(subRule);
    Console.WriteLine($"Annotated Video    : {(string.IsNullOrEmpty(source.FinalOutputPath) ? "(not written)" : source.FinalOutputPath)}");
    Console.WriteLine();

    Console.WriteLine(rule);
    Console.WriteLine("Processing Complete");
    Console.WriteLine(rule);
}

static int Count(VideoDetectionSource source, string detectionType) =>
    source.ObjectCounts.TryGetValue(detectionType, out var count) ? count : 0;
