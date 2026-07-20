using CctvSimulator.Models;
using Microsoft.Extensions.Logging;

namespace CctvSimulator.Services;

public class DetectionIngestionRunner
{
    private readonly ISimulatorDbWriter _writer;
    private readonly ILogger<DetectionIngestionRunner> _logger;

    public DetectionIngestionRunner(ISimulatorDbWriter writer, ILogger<DetectionIngestionRunner> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task<int> RunAsync(IDetectionSource source, CancellationToken ct)
    {
        var count = 0;

        await foreach (var item in source.StreamAsync(ct))
        {
            _logger.LogInformation("{OccurredAt:u} [{Kind}] camera {CameraId}: {Value}",
                item.OccurredAt, item.Kind, item.CameraId, item.Value);

            if (item.Kind == DetectionSourceEventKind.Detection)
                await _writer.InsertDetectionAsync(item.CameraId, item.Value, item.OccurredAt, item.ConfidenceScore, ct);
            else
                await _writer.InsertHealthLogAsync(item.CameraId, item.Value, item.OccurredAt, ct);

            count++;
        }

        return count;
    }
}
