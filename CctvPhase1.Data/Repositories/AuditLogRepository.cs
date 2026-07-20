using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly CctvPhase1DbContext _context;

    public AuditLogRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog> AddAsync(AuditLog log, CancellationToken ct)
    {
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync(ct);
        return log;
    }
}
