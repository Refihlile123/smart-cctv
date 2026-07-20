using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class GuardShift
{
    public int ShiftId { get; set; }

    public string GuardName { get; set; } = null!;

    public DateTime ShiftStart { get; set; }

    public DateTime? ShiftEnd { get; set; }

    public DateTime CreatedAt { get; set; }

}
