using CctvPhase1.Data;

namespace RulesEngine.Services;

public interface IHealthLogProcessor
{
    Task<int> ProcessAsync(CctvPhase1DbContext context, CancellationToken ct);
}
