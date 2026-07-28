using CctvPhase1.Ingestion.Models;
using Microsoft.Extensions.Logging;

namespace CctvPhase1.Ingestion.Services;

public class DetectionIngestionRunner
{
    private readonly IDetectionWriter _writer;
    private readonly ILogger<DetectionIngestionRunner> _logger;

    public DetectionIngestionRunner(IDetectionWriter writer, ILogger<DetectionIngestionRunner> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task<int> RunAsync(IDetectionSource source, CancellationToken ct)
    {
        var count = 0;

        await foreach (var item in source.StreamAsync(ct))
        {
            _logger.LogInformation("{OccurredAt:u} [{Kind}] camera {CameraId}: {Value} (ended {EndedAt:u})",
                item.OccurredAt, item.Kind, item.CameraId, item.Value, item.EndedAt);

            if (item.Kind == DetectionSourceEventKind.Detection)
                await _writer.InsertDetectionAsync(item.CameraId, item.Value, item.OccurredAt, item.ConfidenceScore, ct, item.EndedAt);
            else
                await _writer.InsertHealthLogAsync(item.CameraId, item.Value, item.OccurredAt, ct);

            count++;
        }

        return count;
    }
}
