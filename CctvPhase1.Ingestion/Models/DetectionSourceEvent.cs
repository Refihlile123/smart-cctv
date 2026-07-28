namespace CctvPhase1.Ingestion.Models;

public enum DetectionSourceEventKind
{
    Detection,
    Health,
}

public record DetectionSourceEvent(
    DetectionSourceEventKind Kind,
    int CameraId,
    DateTime OccurredAt,
    string Value,
    double? ConfidenceScore,
    DateTime? EndedAt = null);
