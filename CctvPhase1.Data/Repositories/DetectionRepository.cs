using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvPhase1.Data.Repositories;

public class DetectionRepository : IDetectionRepository
{
    private readonly CctvPhase1DbContext _context;

    public DetectionRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public Task<List<Detection>> GetPendingDetectionsAsync(CancellationToken ct) =>
    _context.Detections
        .Where(d => !_context.Events.Any(e => e.DetectionId == d.DetectionId))
        .OrderBy(d => d.DetectedAt)
        .ToListAsync(ct);

    public async Task<Detection> AddAsync(Detection detection, CancellationToken ct)
    {
        _context.Detections.Add(detection);
        await _context.SaveChangesAsync(ct);
        return detection;
    }
}
