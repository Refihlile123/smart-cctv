using CctvPhase1.Data;

namespace RulesEngine.Services;

public interface IDetectionProcessor
{
    Task<int> ProcessAsync(CctvPhase1DbContext context, CancellationToken ct);
}
