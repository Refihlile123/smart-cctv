
using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvPhase1.Data;

public class CctvPhase1DbContext : DbContext
{
    public CctvPhase1DbContext(DbContextOptions<CctvPhase1DbContext> options)
        : base(options)
    {
    }

    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Camera> Cameras => Set<Camera>();
    public DbSet<CameraZoneMapping> CameraZoneMappings => Set<CameraZoneMapping>();
    public DbSet<Rule> Rules => Set<Rule>();
    public DbSet<Detection> Detections => Set<Detection>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<CameraHealthLog> CameraHealthLogs => Set<CameraHealthLog>();
    public DbSet<GuardShift> GuardShifts => Set<GuardShift>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Zone>(entity =>
        {
            entity.ToTable("zones");
            entity.HasKey(e => e.ZoneId);

            entity.Property(e => e.ZoneId).HasColumnName("zone_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.Description)
                .HasColumnName("description");
            entity.Property(e => e.FloorPlanReference)
                .HasMaxLength(255)
                .HasColumnName("floor_plan_reference");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<Camera>(entity =>
        {
            entity.ToTable("cameras");
            entity.HasKey(e => e.CameraId);

            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.StreamUrl)
                .HasMaxLength(255)
                .HasColumnName("stream_url");
            entity.Property(e => e.InstallDate)
                .HasColumnName("install_date");
            entity.Property(e => e.OperationalStatus)
                .HasMaxLength(20)
                .HasDefaultValueSql("'active'::character varying")
                .HasColumnName("operational_status");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<Rule>(entity =>
        {
            entity.ToTable("rules");
            entity.HasKey(e => e.RuleId);

            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");
            entity.Property(e => e.DayOfWeek)
                .HasMaxLength(10)
                .HasColumnName("day_of_week");
            entity.Property(e => e.StartTime)
                .HasColumnName("start_time");
            entity.Property(e => e.EndTime)
                .HasColumnName("end_time");
            entity.Property(e => e.ExpectedActivity)
                .HasMaxLength(30)
                .HasColumnName("expected_activity");
            entity.Property(e => e.Description)
                .HasColumnName("description");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");

            entity.HasOne(e => e.Zone)
                .WithMany(z => z.Rules)
                .HasForeignKey(e => e.ZoneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CameraZoneMapping>(entity =>
        {
            entity.ToTable("camera_zone_mapping");
            entity.HasKey(e => e.MappingId);

            entity.Property(e => e.MappingId).HasColumnName("mapping_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");
            entity.Property(e => e.FovNotes).HasColumnName("fov_notes");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");

            entity.HasIndex(e => new { e.CameraId, e.ZoneId })
                .IsUnique();

            entity.HasOne(e => e.Camera)
                .WithMany(c => c.CameraZoneMappings)
                .HasForeignKey(e => e.CameraId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Zone)
                .WithMany(z => z.CameraZoneMappings)
                .HasForeignKey(e => e.ZoneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Detection>(entity =>
        {
            entity.ToTable("detections");
            entity.HasKey(e => e.DetectionId);

            entity.Property(e => e.DetectionId).HasColumnName("detection_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.DetectionType)
                .HasMaxLength(20)
                .HasColumnName("detection_type");
            entity.Property(e => e.ConfidenceScore)
                .HasPrecision(4, 3)
                .HasColumnName("confidence_score");
            entity.Property(e => e.DetectedAt)
                .HasColumnName("detected_at");
            entity.Property(e => e.EndedAt)
                .HasColumnName("ended_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");

            entity.HasOne(e => e.Camera)
                .WithMany(c => c.Detections)
                .HasForeignKey(e => e.CameraId)
                .OnDelete(DeleteBehavior.Cascade);

        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("events");
            entity.HasKey(e => e.EventId);

            entity.Property(e => e.EventId).HasColumnName("event_id");
            entity.Property(e => e.DetectionId).HasColumnName("detection_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");
            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.OccurredAt).HasColumnName("occurred_at");
            entity.Property(e => e.Outcome)
                .HasMaxLength(10)
                .HasColumnName("outcome");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");

            entity.HasOne(e => e.Detection)
                .WithMany(d => d.Events)
                .HasForeignKey(e => e.DetectionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Camera)
                .WithMany(c => c.Events)
                .HasForeignKey(e => e.CameraId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Zone)
                .WithMany(z => z.Events)
                .HasForeignKey(e => e.ZoneId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Rule)
                .WithMany(r => r.Events)
                .HasForeignKey(e => e.RuleId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.ToTable("alerts");

            entity.HasKey(a => a.AlertId);

            entity.Property(a => a.AlertId)
                .HasColumnName("alert_id");

            entity.Property(a => a.EventId)
                .HasColumnName("event_id");

            entity.Property(a => a.CameraHealthId)
                .HasColumnName("camera_health_id");

            entity.Property(a => a.Status)
                .HasColumnName("status")
                .HasMaxLength(20);

            entity.Property(a => a.AcknowledgedAt)
                .HasColumnName("acknowledged_at");

            entity.Property(a => a.AcknowledgedBy)
                .HasColumnName("acknowledged_by");

            entity.Property(a => a.ResolvedAt)
                .HasColumnName("resolved_at");

            entity.Property(a => a.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()");


            entity.HasOne(a => a.Event)
                .WithMany(e => e.Alerts)
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(a => a.CameraHealth)
                .WithMany(h => h.Alerts)
                .HasForeignKey(a => a.CameraHealthId)
                .OnDelete(DeleteBehavior.Cascade);
        }); 

        modelBuilder.Entity<CameraHealthLog>(entity =>
        {
            entity.ToTable("camera_health_logs");
            entity.HasKey(e => e.HealthLogId);

            entity.Property(e => e.HealthLogId)
                .HasColumnName("health_log_id");

            entity.Property(e => e.CameraId)
                .HasColumnName("camera_id");

            entity.Property(e => e.CheckedAt)
                .HasColumnName("checked_at");

            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasColumnName("status");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");

            entity.HasOne(e => e.Camera)
                .WithMany(c => c.CameraHealthLogs)
                .HasForeignKey(e => e.CameraId);
        });

        modelBuilder.Entity<GuardShift>(entity =>
        {
            entity.ToTable("guard_shifts");
            entity.HasKey(e => e.ShiftId);

            entity.Property(e => e.ShiftId)
                .HasColumnName("shift_id");

            entity.Property(e => e.GuardName)
                .HasMaxLength(100)
                .HasColumnName("guard_name");

            entity.Property(e => e.ShiftStart)
                .HasColumnName("shift_start");

            entity.Property(e => e.ShiftEnd)
                .HasColumnName("shift_end");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_log");
            entity.HasKey(e => e.AuditLogId);

            entity.Property(e => e.AuditLogId)
                .HasColumnName("audit_log_id");

            entity.Property(e => e.EventType)
                .HasMaxLength(30)
                .HasColumnName("event_type");

            entity.Property(e => e.CameraId)
                .HasColumnName("camera_id");

            entity.Property(e => e.ZoneId)
                .HasColumnName("zone_id");

            entity.Property(e => e.EventId)
                .HasColumnName("event_id");

            entity.Property(e => e.AlertId)
                .HasColumnName("alert_id");

            entity.Property(e => e.Message)
                .HasColumnName("message");

            entity.Property(e => e.OccurredAt)
                .HasColumnName("occurred_at");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
        });
    }
}

