using CctvPhase1.Data.Entities;


namespace CctvPhase1.Data.Repositories;

public interface IAlertRepository
{
    Task<Alert> AddAsync(Alert alert, CancellationToken ct);
}
