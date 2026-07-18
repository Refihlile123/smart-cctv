using System;
using System.Collections.Generic;
using CctvSimulator.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvSimulator.Data;

public partial class CctvSimulatorDbContext : DbContext
{
    public CctvSimulatorDbContext()
    {
    }

    public CctvSimulatorDbContext(DbContextOptions<CctvSimulatorDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Alert> Alerts { get; set; }

    public virtual DbSet<Camera> Cameras { get; set; }

    public virtual DbSet<CameraHealthLog> CameraHealthLogs { get; set; }

    public virtual DbSet<CameraZoneMapping> CameraZoneMappings { get; set; }

    public virtual DbSet<Detection> Detections { get; set; }

    public virtual DbSet<Event> Events { get; set; }

    public virtual DbSet<GuardShift> GuardShifts { get; set; }

    public virtual DbSet<Rule> Rules { get; set; }

    public virtual DbSet<Zone> Zones { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Alert>(entity =>
        {
            entity.HasKey(e => e.AlertId).HasName("alerts_pkey");

            entity.ToTable("alerts");

            entity.HasIndex(e => e.Status, "idx_alerts_status");

            entity.Property(e => e.AlertId).HasColumnName("alert_id");
            entity.Property(e => e.AcknowledgedAt).HasColumnName("acknowledged_at");
            entity.Property(e => e.AcknowledgedBy).HasColumnName("acknowledged_by");
            entity.Property(e => e.CameraHealthId).HasColumnName("camera_health_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.EventId).HasColumnName("event_id");
            entity.Property(e => e.ResolvedAt).HasColumnName("resolved_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'open'::character varying")
                .HasColumnName("status");

            entity.HasOne(d => d.AcknowledgedByNavigation).WithMany(p => p.Alerts)
                .HasForeignKey(d => d.AcknowledgedBy)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("alerts_acknowledged_by_fkey");

            entity.HasOne(d => d.CameraHealth).WithMany(p => p.Alerts)
                .HasForeignKey(d => d.CameraHealthId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("alerts_camera_health_id_fkey");

            entity.HasOne(d => d.Event).WithMany(p => p.Alerts)
                .HasForeignKey(d => d.EventId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("alerts_event_id_fkey");
        });

        modelBuilder.Entity<Camera>(entity =>
        {
            entity.HasKey(e => e.CameraId).HasName("cameras_pkey");

            entity.ToTable("cameras");

            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.InstallDate).HasColumnName("install_date");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.OperationalStatus)
                .HasMaxLength(20)
                .HasDefaultValueSql("'active'::character varying")
                .HasColumnName("operational_status");
            entity.Property(e => e.StreamUrl)
                .HasMaxLength(255)
                .HasColumnName("stream_url");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<CameraHealthLog>(entity =>
        {
            entity.HasKey(e => e.HealthLogId).HasName("camera_health_logs_pkey");

            entity.ToTable("camera_health_logs");

            entity.HasIndex(e => new { e.CameraId, e.CheckedAt }, "idx_camera_health_camera_time");

            entity.Property(e => e.HealthLogId).HasColumnName("health_log_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.CheckedAt).HasColumnName("checked_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasColumnName("status");

            entity.HasOne(d => d.Camera).WithMany(p => p.CameraHealthLogs)
                .HasForeignKey(d => d.CameraId)
                .HasConstraintName("camera_health_logs_camera_id_fkey");
        });

        modelBuilder.Entity<CameraZoneMapping>(entity =>
        {
            entity.HasKey(e => e.MappingId).HasName("camera_zone_mapping_pkey");

            entity.ToTable("camera_zone_mapping");

            entity.HasIndex(e => new { e.CameraId, e.ZoneId }, "camera_zone_mapping_camera_id_zone_id_key").IsUnique();

            entity.HasIndex(e => e.CameraId, "idx_camera_zone_mapping_camera");

            entity.HasIndex(e => e.ZoneId, "idx_camera_zone_mapping_zone");

            entity.Property(e => e.MappingId).HasColumnName("mapping_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.FovNotes).HasColumnName("fov_notes");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");

            entity.HasOne(d => d.Camera).WithMany(p => p.CameraZoneMappings)
                .HasForeignKey(d => d.CameraId)
                .HasConstraintName("camera_zone_mapping_camera_id_fkey");

            entity.HasOne(d => d.Zone).WithMany(p => p.CameraZoneMappings)
                .HasForeignKey(d => d.ZoneId)
                .HasConstraintName("camera_zone_mapping_zone_id_fkey");
        });

        modelBuilder.Entity<Detection>(entity =>
        {
            entity.HasKey(e => e.DetectionId).HasName("detections_pkey");

            entity.ToTable("detections");

            entity.HasIndex(e => new { e.CameraId, e.DetectedAt }, "idx_detections_camera_time");

            entity.Property(e => e.DetectionId).HasColumnName("detection_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.ConfidenceScore)
                .HasPrecision(4, 3)
                .HasColumnName("confidence_score");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DetectedAt).HasColumnName("detected_at");
            entity.Property(e => e.DetectionType)
                .HasMaxLength(20)
                .HasColumnName("detection_type");

            entity.HasOne(d => d.Camera).WithMany(p => p.Detections)
                .HasForeignKey(d => d.CameraId)
                .HasConstraintName("detections_camera_id_fkey");
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.EventId).HasName("events_pkey");

            entity.ToTable("events");

            entity.HasIndex(e => e.Outcome, "idx_events_outcome");

            entity.HasIndex(e => new { e.ZoneId, e.OccurredAt }, "idx_events_zone_time");

            entity.Property(e => e.EventId).HasColumnName("event_id");
            entity.Property(e => e.CameraId).HasColumnName("camera_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DetectionId).HasColumnName("detection_id");
            entity.Property(e => e.OccurredAt).HasColumnName("occurred_at");
            entity.Property(e => e.Outcome)
                .HasMaxLength(10)
                .HasColumnName("outcome");
            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");

            entity.HasOne(d => d.Camera).WithMany(p => p.Events)
                .HasForeignKey(d => d.CameraId)
                .HasConstraintName("events_camera_id_fkey");

            entity.HasOne(d => d.Detection).WithMany(p => p.Events)
                .HasForeignKey(d => d.DetectionId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("events_detection_id_fkey");

            entity.HasOne(d => d.Rule).WithMany(p => p.Events)
                .HasForeignKey(d => d.RuleId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("events_rule_id_fkey");

            entity.HasOne(d => d.Zone).WithMany(p => p.Events)
                .HasForeignKey(d => d.ZoneId)
                .HasConstraintName("events_zone_id_fkey");
        });

        modelBuilder.Entity<GuardShift>(entity =>
        {
            entity.HasKey(e => e.ShiftId).HasName("guard_shifts_pkey");

            entity.ToTable("guard_shifts");

            entity.Property(e => e.ShiftId).HasColumnName("shift_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.GuardName)
                .HasMaxLength(100)
                .HasColumnName("guard_name");
            entity.Property(e => e.ShiftEnd).HasColumnName("shift_end");
            entity.Property(e => e.ShiftStart).HasColumnName("shift_start");
        });

        modelBuilder.Entity<Rule>(entity =>
        {
            entity.HasKey(e => e.RuleId).HasName("rules_pkey");

            entity.ToTable("rules");

            entity.HasIndex(e => new { e.ZoneId, e.IsActive }, "idx_rules_zone_active");

            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DayOfWeek)
                .HasMaxLength(10)
                .HasColumnName("day_of_week");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.EndTime).HasColumnName("end_time");
            entity.Property(e => e.ExpectedActivity)
                .HasMaxLength(30)
                .HasColumnName("expected_activity");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.StartTime).HasColumnName("start_time");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
            entity.Property(e => e.ZoneId).HasColumnName("zone_id");

            entity.HasOne(d => d.Zone).WithMany(p => p.Rules)
                .HasForeignKey(d => d.ZoneId)
                .HasConstraintName("rules_zone_id_fkey");
        });

        modelBuilder.Entity<Zone>(entity =>
        {
            entity.HasKey(e => e.ZoneId).HasName("zones_pkey");

            entity.ToTable("zones");

            entity.Property(e => e.ZoneId).HasColumnName("zone_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.FloorPlanReference)
                .HasMaxLength(255)
                .HasColumnName("floor_plan_reference");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
