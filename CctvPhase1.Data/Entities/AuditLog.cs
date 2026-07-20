using System;
using System.Collections.Generic;

namespace CctvPhase1.Data.Entities;
public partial class AuditLog
{
    public int AuditLogId { get; set; }

    public string EventType { get; set; } = null!;

    public int? CameraId { get; set; }
    public int? ZoneId { get; set; }
    public int? EventId { get; set; }
    public int? AlertId { get; set; }

    public string? Message { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public static class AuditEventTypes
{
    public const string Detection = "detection";
    public const string CameraHealth = "camera_health";
    public const string RuleEvaluation = "rule_evaluation";
    public const string AlertCreated = "alert_created";
    public const string AlertClosed = "alert_closed";
    public const string GuardAcknowledged = "guard_acknowledged";
    public const string System = "system";
}
