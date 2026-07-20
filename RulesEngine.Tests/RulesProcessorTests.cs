using CctvPhase1.Data;
using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RulesEngine.Services;
using Xunit;

namespace RulesEngine.Tests;

public class RulesProcessorTests
{
    private static IDbContextFactory<CctvPhase1DbContext> CreateFactory(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContextFactory<CctvPhase1DbContext>(options => options.UseInMemoryDatabase(dbName));
        return services.BuildServiceProvider().GetRequiredService<IDbContextFactory<CctvPhase1DbContext>>();
    }

    private static async Task<(int cameraId, int zoneId)> SeedCameraInZoneAsync(
        IDbContextFactory<CctvPhase1DbContext> factory, string cameraName, string zoneName)
    {
        await using var context = await factory.CreateDbContextAsync();

        var zone = new Zone { Name = zoneName, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var camera = new Camera { Name = cameraName, StreamUrl = "test://", OperationalStatus = "online", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        context.Zones.Add(zone);
        context.Cameras.Add(camera);
        await context.SaveChangesAsync();

        context.CameraZoneMappings.Add(new CameraZoneMapping { CameraId = camera.CameraId, ZoneId = zone.ZoneId, CreatedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();

        return (camera.CameraId, zone.ZoneId);
    }

    [Fact]
    public async Task ProcessPendingDetectionsAsync_CreatesExpectedEvent_WhenRuleMatchesActivityExpected()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        var (cameraId, zoneId) = await SeedCameraInZoneAsync(factory, "Entrance Cam", "Main Entrance");

        await using (var context = await factory.CreateDbContextAsync())
        {
            context.Rules.Add(new Rule
            {
                ZoneId = zoneId,
                StartTime = new TimeOnly(7, 0),
                EndTime = new TimeOnly(19, 0),
                ExpectedActivity = "activity_expected",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            context.Detections.Add(new Detection
            {
                CameraId = cameraId,
                DetectionType = "person",
                DetectedAt = new DateTime(2026, 7, 19, 9, 0, 0),
                ConfidenceScore = 0.9m,
                CreatedAt = DateTime.UtcNow,
            });
            await context.SaveChangesAsync();
        }

        var processor = CreateProcessor(factory);
        var count = await processor.ProcessPendingDetectionsAsync(CancellationToken.None);

        Assert.Equal(1, count);

        await using var assertContext = await factory.CreateDbContextAsync();
        var evt = Assert.Single(assertContext.Events);
        Assert.Equal("expected", evt.Outcome);
        Assert.Empty(assertContext.Alerts);
    }

    [Fact]
    public async Task ProcessPendingDetectionsAsync_CreatesAnomalyAndAlert_WhenNoRuleCoversTheTime()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        var (cameraId, _) = await SeedCameraInZoneAsync(factory, "Server Room Cam", "Server Room");

        await using (var context = await factory.CreateDbContextAsync())
        {
            // No rules seeded at all — default-to-anomaly path.
            context.Detections.Add(new Detection
            {
                CameraId = cameraId,
                DetectionType = "person",
                DetectedAt = new DateTime(2026, 7, 19, 2, 0, 0),
                ConfidenceScore = 0.95m,
                CreatedAt = DateTime.UtcNow,
            });
            await context.SaveChangesAsync();
        }

        var processor = CreateProcessor(factory);
        await processor.ProcessPendingDetectionsAsync(CancellationToken.None);

        await using var assertContext = await factory.CreateDbContextAsync();
        var evt = Assert.Single(assertContext.Events);
        Assert.Equal("anomaly", evt.Outcome);

        var alert = Assert.Single(assertContext.Alerts);
        Assert.Equal(evt.EventId, alert.EventId);
        Assert.Equal("open", alert.Status);

        var auditEntry = Assert.Single(assertContext.AuditLogs);
        Assert.Equal(AuditEventTypes.AlertCreated, auditEntry.EventType);
        Assert.Equal(alert.AlertId, auditEntry.AlertId);
    }

    [Fact]
    public async Task ProcessPendingDetectionsAsync_IsIdempotent_SkipsAlreadyProcessedDetections()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        var (cameraId, _) = await SeedCameraInZoneAsync(factory, "Cam", "Zone");

        await using (var context = await factory.CreateDbContextAsync())
        {
            context.Detections.Add(new Detection
            {
                CameraId = cameraId,
                DetectionType = "motion",
                DetectedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
            });
            await context.SaveChangesAsync();
        }

        var processor = CreateProcessor(factory);

        var firstRun = await processor.ProcessPendingDetectionsAsync(CancellationToken.None);
        var secondRun = await processor.ProcessPendingDetectionsAsync(CancellationToken.None);

        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun); 
    }

    [Fact]
    public async Task ProcessPendingHealthLogsAsync_RaisesAlert_ForOfflineStatus_NotForOnline()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        var (cameraId, _) = await SeedCameraInZoneAsync(factory, "Cam", "Zone");

        await using (var context = await factory.CreateDbContextAsync())
        {
            context.CameraHealthLogs.Add(new CameraHealthLog { CameraId = cameraId, Status = "online", CheckedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
            context.CameraHealthLogs.Add(new CameraHealthLog { CameraId = cameraId, Status = "offline", CheckedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
            await context.SaveChangesAsync();
        }

        var processor = CreateProcessor(factory);
        var count = await processor.ProcessPendingHealthLogsAsync(CancellationToken.None);

        Assert.Equal(1, count); 

        await using var assertContext = await factory.CreateDbContextAsync();
        var alert = Assert.Single(assertContext.Alerts);
        Assert.NotNull(alert.CameraHealthId);
    }

    private static RulesProcessor CreateProcessor(IDbContextFactory<CctvPhase1DbContext> factory) =>
        new(
            factory,
            new DetectionProcessor(new RuleEvaluator(), NullLogger<DetectionProcessor>.Instance),
            new HealthLogProcessor(NullLogger<HealthLogProcessor>.Instance));
}
