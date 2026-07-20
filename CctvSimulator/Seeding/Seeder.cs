using CctvPhase1.Data;
using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CctvSimulator.Seeding;

public interface ISeeder
{
    Task SeedAsync(string seedFilePath, CancellationToken ct);
}

public class Seeder : ISeeder
{
    private readonly IDbContextFactory<CctvPhase1DbContext> _contextFactory;
    private readonly ILogger<Seeder> _logger;

    public Seeder(IDbContextFactory<CctvPhase1DbContext> contextFactory, ILogger<Seeder> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task SeedAsync(string seedFilePath, CancellationToken ct)
    {
        if (!File.Exists(seedFilePath))
            throw new FileNotFoundException($"Seed data file not found: {seedFilePath}");

        var json = await File.ReadAllTextAsync(seedFilePath, ct);
        var seedData = JsonSerializer.Deserialize<SeedData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? throw new InvalidOperationException($"Failed to parse seed file: {seedFilePath}");

        await using var context = await _contextFactory.CreateDbContextAsync(ct);

        await SeedZonesAsync(context, seedData.Zones, ct);
        await SeedCamerasAsync(context, seedData.Cameras, ct);
        await SeedCameraZoneMappingsAsync(context, seedData.CameraZoneMappings, ct);
        await SeedRulesAsync(context, seedData.Rules, ct);

        _logger.LogInformation("Seeding complete");
    }

    private async Task SeedZonesAsync(CctvPhase1DbContext context, List<SeedZone> zones, CancellationToken ct)
    {
        foreach (var z in zones)
        {
            var exists = await context.Zones.AnyAsync(existing => existing.Name == z.Name, ct);
            if (exists)
            {
                _logger.LogInformation("Zone '{Name}' already exists — skipping", z.Name);
                continue;
            }

            context.Zones.Add(new Zone
            {
                Name = z.Name,
                Description = z.Description,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            _logger.LogInformation("Seeding zone '{Name}'", z.Name);
        }

        await context.SaveChangesAsync(ct);
    }

    private async Task SeedCamerasAsync(CctvPhase1DbContext context, List<SeedCamera> cameras, CancellationToken ct)
    {
        foreach (var cam in cameras)
        {
            var exists = await context.Cameras.AnyAsync(existing => existing.Name == cam.Name, ct);
            if (exists)
            {
                _logger.LogInformation("Camera '{Name}' already exists — skipping", cam.Name);
                continue;
            }

            context.Cameras.Add(new Camera
            {
                Name = cam.Name,
                StreamUrl = cam.StreamUrl,
                InstallDate = DateOnly.FromDateTime(DateTime.UtcNow),
                OperationalStatus = "active",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            _logger.LogInformation("Seeding camera '{Name}'", cam.Name);
        }

        await context.SaveChangesAsync(ct);
    }

    private async Task SeedCameraZoneMappingsAsync(CctvPhase1DbContext context, List<SeedCameraZoneMapping> mappings, CancellationToken ct)
    {
        foreach (var m in mappings)
        {
            var camera = await context.Cameras.FirstOrDefaultAsync(c => c.Name == m.CameraName, ct)
                         ?? throw new InvalidOperationException($"Seed error: camera '{m.CameraName}' not found. Check zones/cameras seeded before mappings.");
            var zone = await context.Zones.FirstOrDefaultAsync(z => z.Name == m.ZoneName, ct)
                       ?? throw new InvalidOperationException($"Seed error: zone '{m.ZoneName}' not found.");

            var exists = await context.CameraZoneMappings.AnyAsync(
                existing => existing.CameraId == camera.CameraId && existing.ZoneId == zone.ZoneId, ct);
            if (exists)
            {
                _logger.LogInformation("Mapping '{Camera}' -> '{Zone}' already exists — skipping", m.CameraName, m.ZoneName);
                continue;
            }

            context.CameraZoneMappings.Add(new CameraZoneMapping
            {
                CameraId = camera.CameraId,
                ZoneId = zone.ZoneId,
                FovNotes = m.FovNotes,
                CreatedAt = DateTime.UtcNow,
            });
            _logger.LogInformation("Seeding mapping '{Camera}' -> '{Zone}'", m.CameraName, m.ZoneName);
        }

        await context.SaveChangesAsync(ct);
    }

    private async Task SeedRulesAsync(CctvPhase1DbContext context, List<SeedRule> rules, CancellationToken ct)
    {
        foreach (var r in rules)
        {
            if (r.ExpectedActivity is not ("activity_expected" or "no_activity_expected"))
                throw new InvalidOperationException(
                    $"Invalid expectedActivity '{r.ExpectedActivity}' for zone '{r.ZoneName}'. " +
                    "Must be 'activity_expected' or 'no_activity_expected'.");

            var zone = await context.Zones.FirstOrDefaultAsync(z => z.Name == r.ZoneName, ct)
                       ?? throw new InvalidOperationException($"Seed error: zone '{r.ZoneName}' not found.");

            var exists = await context.Rules.AnyAsync(existing =>
                existing.ZoneId == zone.ZoneId &&
                existing.StartTime == r.StartTime &&
                existing.EndTime == r.EndTime &&
                existing.DayOfWeek == r.DayOfWeek, ct);
            if (exists)
            {
                _logger.LogInformation("Rule for zone '{Zone}' ({Start}-{End}) already exists — skipping", r.ZoneName, r.StartTime, r.EndTime);
                continue;
            }

            context.Rules.Add(new Rule
            {
                ZoneId = zone.ZoneId,
                DayOfWeek = r.DayOfWeek,
                StartTime = r.StartTime,
                EndTime = r.EndTime,
                ExpectedActivity = r.ExpectedActivity,
                Description = r.Description,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            _logger.LogInformation("Seeding rule for zone '{Zone}': {Activity} {Start}-{End}", r.ZoneName, r.ExpectedActivity, r.StartTime, r.EndTime);
        }

        await context.SaveChangesAsync(ct);
    }
}
