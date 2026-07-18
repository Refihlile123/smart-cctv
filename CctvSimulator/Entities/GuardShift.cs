using System;
using System.Collections.Generic;

namespace CctvSimulator.Entities;

public partial class GuardShift
{
    public int ShiftId { get; set; }

    public string GuardName { get; set; } = null!;

    public DateTime ShiftStart { get; set; }

    public DateTime? ShiftEnd { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}
