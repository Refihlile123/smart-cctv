using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class Event
{
    public int EventId { get; set; }

    public int? DetectionId { get; set; }

    public int CameraId { get; set; }

    public int ZoneId { get; set; }

    public int? RuleId { get; set; }

    public DateTime OccurredAt { get; set; }

    public string Outcome { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Alert> Alerts { get; set; } = new List<Alert>();

    public virtual Camera Camera { get; set; } = null!;

    public virtual Detection? Detection { get; set; }

    public virtual Rule? Rule { get; set; }
    
    public virtual Zone Zone { get; set; } = null!;
}
