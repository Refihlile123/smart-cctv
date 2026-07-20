using Microsoft.EntityFrameworkCore;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public class CameraRepository : ICameraRepository
{
    private readonly CctvPhase1DbContext _context;

    public CameraRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public Task<bool> ExistsAsync(int cameraId, CancellationToken ct) =>
        _context.Cameras.AnyAsync(c => c.CameraId == cameraId, ct);

    public Task<List<int>> GetZoneIdsForCameraAsync(int cameraId, CancellationToken ct) =>
        _context.CameraZoneMappings
            .Where(m => m.CameraId == cameraId)
            .Select(m => m.ZoneId)
            .ToListAsync(ct);
}
