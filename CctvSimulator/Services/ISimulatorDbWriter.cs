namespace CctvSimulator.Services;

public interface ISimulatorDbWriter
{
    Task InsertDetectionAsync(int cameraId, string detectionType, DateTime detectedAt, double? confidenceScore, CancellationToken ct);
    Task InsertHealthLogAsync(int cameraId, string status, DateTime checkedAt, CancellationToken ct);
}
