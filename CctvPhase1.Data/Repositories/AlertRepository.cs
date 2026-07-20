using CctvPhase1.Data.Entities;


namespace CctvPhase1.Data.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly CctvPhase1DbContext _context;

    public AlertRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public async Task<Alert> AddAsync(Alert alert, CancellationToken ct)
    {
        _context.Alerts.Add(alert);
        await _context.SaveChangesAsync(ct);
        return alert;
    }
}
