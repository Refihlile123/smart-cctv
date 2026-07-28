using CctvPhase1.Ingestion.Models;

namespace CctvPhase1.Ingestion.Services;

public interface IDetectionSource
{
    IAsyncEnumerable<DetectionSourceEvent> StreamAsync(CancellationToken ct);
}
