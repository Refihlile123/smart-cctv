using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class CameraZoneMapping
{
    public int MappingId { get; set; }

    public int CameraId { get; set; }

    public int ZoneId { get; set; }

    public string? FovNotes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Camera Camera { get; set; } = null!;

    public virtual Zone Zone { get; set; } = null!;
}
