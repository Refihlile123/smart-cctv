using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class Rule
{
    public int RuleId { get; set; }

    public int ZoneId { get; set; }

    public string? DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public string ExpectedActivity { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();

    public virtual Zone Zone { get; set; } = null!;
}
