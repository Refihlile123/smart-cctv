using CctvPhase1.Data;
using CctvSimulator.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CctvSimulator.Tests;

public class SeederTests
{
    private static IDbContextFactory<CctvPhase1DbContext> CreateInMemoryFactory(string dbName)
    {
        var services = new ServiceCollection()
            .AddDbContextFactory<CctvPhase1DbContext>(options => options.UseInMemoryDatabase(dbName))
            .BuildServiceProvider();

        return services.GetRequiredService<IDbContextFactory<CctvPhase1DbContext>>();
    }

    private static string WriteSeedFile(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"seed_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private const string SampleSeed = """
    {
      "zones": [{ "name": "Main Entrance", "description": "Front door" }],
      "cameras": [{ "name": "Main Entrance Camera", "streamUrl": "simulator://camera1" }],
      "cameraZoneMappings": [{ "cameraName": "Main Entrance Camera", "zoneName": "Main Entrance", "fovNotes": "Covers the door" }],
      "rules": [{ "zoneName": "Main Entrance", "dayOfWeek": null, "startTime": "07:00:00", "endTime": "19:00:00", "expectedActivity": "activity_expected", "description": "Business hours" }]
    }
    """;

    [Fact]
    public async Task SeedAsync_CreatesZonesCamerasMappingsAndRules()
    {
        var factory = CreateInMemoryFactory(nameof(SeedAsync_CreatesZonesCamerasMappingsAndRules));
        var seeder = new Seeder(factory, NullLogger<Seeder>.Instance);
        var seedPath = WriteSeedFile(SampleSeed);

        await seeder.SeedAsync(seedPath, CancellationToken.None);

        await using var context = await factory.CreateDbContextAsync();
        Assert.Single(context.Zones);
        Assert.Single(context.Cameras);
        Assert.Single(context.CameraZoneMappings);
        Assert.Single(context.Rules);
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent_WhenRunTwice()
    {
        var factory = CreateInMemoryFactory(nameof(SeedAsync_IsIdempotent_WhenRunTwice));
        var seeder = new Seeder(factory, NullLogger<Seeder>.Instance);
        var seedPath = WriteSeedFile(SampleSeed);

        await seeder.SeedAsync(seedPath, CancellationToken.None);
        await seeder.SeedAsync(seedPath, CancellationToken.None); 

        await using var context = await factory.CreateDbContextAsync();
        Assert.Single(context.Zones);
        Assert.Single(context.Cameras);
        Assert.Single(context.CameraZoneMappings);
        Assert.Single(context.Rules);
    }

    [Fact]
    public async Task SeedAsync_Throws_WhenMappingReferencesUnknownCamera()
    {
        var factory = CreateInMemoryFactory(nameof(SeedAsync_Throws_WhenMappingReferencesUnknownCamera));
        var seeder = new Seeder(factory, NullLogger<Seeder>.Instance);
        var seedPath = WriteSeedFile("""
        {
          "zones": [{ "name": "Main Entrance" }],
          "cameras": [],
          "cameraZoneMappings": [{ "cameraName": "Nonexistent Camera", "zoneName": "Main Entrance" }],
          "rules": []
        }
        """);

        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(seedPath, CancellationToken.None));
    }
}
