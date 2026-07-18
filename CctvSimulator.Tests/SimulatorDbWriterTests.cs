using CctvSimulator.Data;
using CctvSimulator.Entities;
using CctvSimulator.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CctvSimulator.Tests;

public class SimulatorDbWriterTests
{
    private static IDbContextFactory<CctvSimulatorDbContext> CreateFactory(string dbName)
    {
    
        var services = new ServiceCollection();
        services.AddDbContextFactory<CctvSimulatorDbContext>(options => options.UseInMemoryDatabase(dbName));
        return services.BuildServiceProvider().GetRequiredService<IDbContextFactory<CctvSimulatorDbContext>>();
    }

    [Fact]
    public async Task InsertDetectionAsync_Throws_WhenCameraDoesNotExist()
    {
        var factory = CreateFactory(Guid.NewGuid().ToString());
        var writer = new SimulatorDbWriter(factory, NullLogger<SimulatorDbWriter>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            writer.InsertDetectionAsync(cameraId: 1, "person", DateTime.UtcNow, 0.9, CancellationToken.None));
    }

    [Fact]
    public async Task InsertDetectionAsync_AddsRow_WhenCameraExists()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        await SeedCameraAsync(factory, cameraId: 1);

        var writer = new SimulatorDbWriter(factory, NullLogger<SimulatorDbWriter>.Instance);
        await writer.InsertDetectionAsync(cameraId: 1, "person", DateTime.UtcNow, 0.87, CancellationToken.None);

        await using var context = await factory.CreateDbContextAsync();
        var detection = Assert.Single(context.Detections);
        Assert.Equal("person", detection.DetectionType);
        Assert.Equal((decimal?)0.87m, detection.ConfidenceScore);
    }

    [Fact]
    public async Task InsertHealthLogAsync_AddsRow_WhenCameraExists()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = CreateFactory(dbName);
        await SeedCameraAsync(factory, cameraId: 3);

        var writer = new SimulatorDbWriter(factory, NullLogger<SimulatorDbWriter>.Instance);
        await writer.InsertHealthLogAsync(cameraId: 3, "offline", DateTime.UtcNow, CancellationToken.None);

        await using var context = await factory.CreateDbContextAsync();
        var log = Assert.Single(context.CameraHealthLogs);
        Assert.Equal("offline", log.Status);
    }

    private static async Task SeedCameraAsync(IDbContextFactory<CctvSimulatorDbContext> factory, int cameraId)
    {
        await using var context = await factory.CreateDbContextAsync();
        context.Cameras.Add(new Camera
        {
            CameraId = cameraId,
            Name = $"Camera {cameraId}",
            StreamUrl = "rtsp://example.test/stream",
            OperationalStatus = "online",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });
        await context.SaveChangesAsync();
    }
}
