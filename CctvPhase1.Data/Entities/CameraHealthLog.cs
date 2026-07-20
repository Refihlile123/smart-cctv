using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class CameraHealthLog
{
    public int HealthLogId { get; set; }

    public int CameraId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CheckedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public virtual Camera Camera { get; set; } = null!;
}
