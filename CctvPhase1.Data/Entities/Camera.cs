using System;
using System.Collections.Generic;
using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Entities;

public partial class Camera
{
    public int CameraId { get; set; }

    public string Name { get; set; } = null!;

    public string StreamUrl { get; set; } = null!;

    public DateOnly? InstallDate { get; set; }

    public string OperationalStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<CameraHealthLog> CameraHealthLogs { get; set; } = new List<CameraHealthLog>();

    public virtual ICollection<CameraZoneMapping> CameraZoneMappings { get; set; } = new List<CameraZoneMapping>();

    public virtual ICollection<Detection> Detections { get; set; } = new List<Detection>();

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();
}
