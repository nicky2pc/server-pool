using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ServerPool.Application.Models;
using ServerPool.Infrastructure.Data;

namespace ServerPool.Infrastructure.BackgroundServices;

public class ServerStateWorker : BackgroundService
{
    private static readonly TimeSpan BootDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RentDuration = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ServerStateWorker> _logger;

    public ServerStateWorker(IServiceScopeFactory scopeFactory, ILogger<ServerStateWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ServerStateWorker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessTransitionsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ServerStateWorker");
            }

            await Task.Delay(PollingInterval, stoppingToken);
        }
    }

    private async Task ProcessTransitionsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var bootCutoff = now - BootDuration;
        var bootingServers = await context.Servers
            .Where(s => s.Status == ServerStatus.Booting && s.BootStartedAt <= bootCutoff)
            .ToListAsync(ct);

        foreach (var server in bootingServers)
        {
            server.Status = ServerStatus.Rented;
            server.RentedAt = DateTime.UtcNow;
            server.BootStartedAt = null;
            _logger.LogInformation("Server {Id} ({Name}): Booting → Rented after boot", server.Id, server.Name);
        }

        var rentCutoff = now - RentDuration;
        var expiredServers = await context.Servers
            .Where(s => s.Status == ServerStatus.Rented && s.RentedAt <= rentCutoff)
            .ToListAsync(ct);

        foreach (var server in expiredServers)
        {
            _logger.LogInformation("Server {Id} ({Name}): Rented → Off (auto-shutdown, was rented by {User})",
                server.Id, server.Name, server.RentedBy);
            server.Status = ServerStatus.Off;
            server.RentedBy = null;
            server.RentedAt = null;
        }

        if (bootingServers.Count > 0 || expiredServers.Count > 0)
            await context.SaveChangesAsync(ct);
    }
}
