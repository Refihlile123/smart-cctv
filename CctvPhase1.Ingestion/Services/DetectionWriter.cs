using CctvPhase1.Data;
using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CctvPhase1.Ingestion.Services;

public class DetectionWriter : IDetectionWriter
{
    private readonly IDbContextFactory<CctvPhase1DbContext> _contextFactory;
    private readonly ILogger<DetectionWriter> _logger;

    public DetectionWriter(IDbContextFactory<CctvPhase1DbContext> contextFactory, ILogger<DetectionWriter> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task InsertDetectionAsync(
        int cameraId, string detectionType, DateTime detectedAt, double? confidenceScore,
        CancellationToken ct, DateTime? endedAt = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        await EnsureCameraExistsAsync(context, cameraId, ct);

        context.Detections.Add(new Detection
        {
            CameraId = cameraId,
            DetectionType = detectionType,
            DetectedAt = detectedAt,
            EndedAt = endedAt,
            ConfidenceScore = (decimal?)confidenceScore,
            CreatedAt = DateTime.UtcNow,
        });

        await context.SaveChangesAsync(ct);
        _logger.LogDebug("Inserted detection for camera {CameraId} ({DetectionType}), ended {EndedAt}", cameraId, detectionType, endedAt);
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

    private static async Task EnsureCameraExistsAsync(CctvPhase1DbContext context, int cameraId, CancellationToken ct)
    {
        var exists = await context.Cameras.AnyAsync(c => c.CameraId == cameraId, ct);

        if (!exists)
            throw new InvalidOperationException(
                $"Camera {cameraId} does not exist in the `cameras` table. " +
                "Run the seeder first, or fix the cameraId in your scenario file.");
    }
}
