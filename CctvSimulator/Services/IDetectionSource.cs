using CctvSimulator.Models;

namespace CctvSimulator.Services;

public interface IDetectionSource
{
    IAsyncEnumerable<DetectionSourceEvent> StreamAsync(CancellationToken ct);
}
