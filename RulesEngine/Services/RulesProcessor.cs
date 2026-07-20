using CctvPhase1.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace RulesEngine.Services;

public interface IRulesProcessor
{
    Task<int> ProcessPendingDetectionsAsync(CancellationToken ct);
    Task<int> ProcessPendingHealthLogsAsync(CancellationToken ct);
}


public class RulesProcessor : IRulesProcessor
{
    private readonly IDbContextFactory<CctvPhase1DbContext> _contextFactory;
    private readonly IDetectionProcessor _detectionProcessor;
    private readonly IHealthLogProcessor _healthLogProcessor;

    public RulesProcessor(
        IDbContextFactory<CctvPhase1DbContext> contextFactory,
        IDetectionProcessor detectionProcessor,
        IHealthLogProcessor healthLogProcessor)
    {
        _contextFactory = contextFactory;
        _detectionProcessor = detectionProcessor;
        _healthLogProcessor = healthLogProcessor;
    }

    public async Task<int> ProcessPendingDetectionsAsync(CancellationToken ct)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        return await _detectionProcessor.ProcessAsync(context, ct);
    }

    public async Task<int> ProcessPendingHealthLogsAsync(CancellationToken ct)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        return await _healthLogProcessor.ProcessAsync(context, ct);
    }
}
