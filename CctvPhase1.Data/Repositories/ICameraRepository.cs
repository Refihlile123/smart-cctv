namespace CctvPhase1.Data.Repositories;

public interface ICameraRepository
{
    Task<bool> ExistsAsync(int cameraId, CancellationToken ct);

    Task<List<int>> GetZoneIdsForCameraAsync(int cameraId, CancellationToken ct);
}
