using CctvSimulator.Data;
using CctvSimulator.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CctvSimulator.Services;

public class SimulatorDbWriter : ISimulatorDbWriter
{
    private readonly IDbContextFactory<CctvSimulatorDbContext> _contextFactory;
    private readonly ILogger<SimulatorDbWriter> _logger;

    public SimulatorDbWriter(IDbContextFactory<CctvSimulatorDbContext> contextFactory, ILogger<SimulatorDbWriter> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task InsertDetectionAsync(
        int cameraId, string detectionType, DateTime detectedAt, double? confidenceScore, CancellationToken ct)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        await EnsureCameraExistsAsync(context, cameraId, ct);

        context.Detections.Add(new Detection
        {
            CameraId = cameraId,
            DetectionType = detectionType,
            DetectedAt = detectedAt,
            ConfidenceScore = (decimal?)confidenceScore,
            CreatedAt = DateTime.UtcNow,
        });

        await context.SaveChangesAsync(ct);
        _logger.LogDebug("Inserted detection for camera {CameraId} ({DetectionType})", cameraId, detectionType);
    }

    public async Task InsertHealthLogAsync(int cameraId, string status, DateTime checkedAt, CancellationToken ct)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        await EnsureCameraExistsAsync(context, cameraId, ct);

        context.CameraHealthLogs.Add(new CameraHealthLog
        {
            CameraId = cameraId,
            Status = status,
            CheckedAt = DateTime.SpecifyKind(checkedAt, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
        });

        await context.SaveChangesAsync(ct);
        _logger.LogDebug("Inserted health log for camera {CameraId}: {Status}", cameraId, status);
    }

    private static async Task EnsureCameraExistsAsync(CctvSimulatorDbContext context, int cameraId, CancellationToken ct)
    {
        var exists = await context.Cameras.AnyAsync(c => c.CameraId == cameraId, ct);

        if (!exists)
            throw new InvalidOperationException(
                $"Camera {cameraId} does not exist in the `cameras` table. " +
                "Add it first, or fix the cameraId in your scenario file.");
    }
}
