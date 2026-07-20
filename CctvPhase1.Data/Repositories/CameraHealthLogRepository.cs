using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvPhase1.Data.Repositories;

public class CameraHealthLogRepository : ICameraHealthLogRepository
{
    private readonly CctvPhase1DbContext _context;

    public CameraHealthLogRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public Task<List<CameraHealthLog>> GetPendingAlertableLogsAsync(CancellationToken ct)
    {
        return _context.CameraHealthLogs
            .Where(h =>
                h.Status == "offline" &&
                !_context.Alerts.Any(a => a.CameraHealthId == h.HealthLogId))
            .OrderBy(h => h.CheckedAt)
            .ToListAsync(ct);
    }

    public async Task<CameraHealthLog> AddAsync(CameraHealthLog log, CancellationToken ct)
    {
        _context.CameraHealthLogs.Add(log);
        await _context.SaveChangesAsync(ct);
        return log;
    }
}
