namespace CctvPhase1.Ingestion.Services;

public interface IDetectionWriter
{
    Task InsertDetectionAsync(
        int cameraId, string detectionType, DateTime detectedAt, double? confidenceScore,
        CancellationToken ct, DateTime? endedAt = null);
    Task InsertHealthLogAsync(int cameraId, string status, DateTime checkedAt, CancellationToken ct);
}
