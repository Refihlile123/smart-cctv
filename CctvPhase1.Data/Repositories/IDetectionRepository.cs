using CctvPhase1.Data.Entities;


namespace CctvPhase1.Data.Repositories;

public interface IDetectionRepository
{
    Task<List<Detection>> GetPendingDetectionsAsync(CancellationToken ct);

    Task<Detection> AddAsync(Detection detection, CancellationToken ct);
}
