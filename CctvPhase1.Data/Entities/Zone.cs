using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class Zone
{
    public int ZoneId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public string? FloorPlanReference { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<CameraZoneMapping> CameraZoneMappings { get; set; } = new List<CameraZoneMapping>();

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();

    public virtual ICollection<Rule> Rules { get; set; } = new List<Rule>();
}
