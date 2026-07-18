using System;
using System.Collections.Generic;

namespace CctvSimulator.Entities;

public partial class Alert
{
    public int AlertId { get; set; }

    public int? EventId { get; set; }

    public int? CameraHealthId { get; set; }

    public string Status { get; set; } = null!;

    public int? AcknowledgedBy { get; set; }

    public DateTime? AcknowledgedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual GuardShift? AcknowledgedByNavigation { get; set; }

    public virtual CameraHealthLog? CameraHealth { get; set; }

    public virtual Event? Event { get; set; }
}
