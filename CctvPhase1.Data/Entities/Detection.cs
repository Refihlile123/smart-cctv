using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;
public partial class Detection
{
    public int DetectionId { get; set; }

    public int CameraId { get; set; }

    public string DetectionType { get; set; } = null!;

    public DateTime DetectedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public decimal? ConfidenceScore { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Camera Camera { get; set; } = null!;

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();
}
