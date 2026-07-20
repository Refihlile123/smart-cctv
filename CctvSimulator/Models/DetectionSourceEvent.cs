namespace CctvSimulator.Models;

public enum DetectionSourceEventKind
{
    Detection,
    Health,
}

// What every IDetectionSource emits, one item per sighting. Value holds
// the detection type ("person"/"motion") or health status
// ("online"/"offline"/"tamper_suspected") depending on Kind — same
// vocabulary the `detections` and `camera_health_logs` tables use, so
// DetectionIngestionRunner can pass it straight through to ISimulatorDbWriter.
public record DetectionSourceEvent(
    DetectionSourceEventKind Kind,
    int CameraId,
    DateTime OccurredAt,
    string Value,
    double? ConfidenceScore);
