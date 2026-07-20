using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public interface ICameraHealthLogRepository
{
    Task<List<CameraHealthLog>> GetPendingAlertableLogsAsync(CancellationToken ct);

    Task<CameraHealthLog> AddAsync(CameraHealthLog log, CancellationToken ct);
}
