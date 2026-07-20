using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public interface IAuditLogRepository
{
    Task<AuditLog> AddAsync(AuditLog log, CancellationToken ct);
}
