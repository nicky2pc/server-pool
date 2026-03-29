using Microsoft.Extensions.Logging;
using ServerPool.Application.DTOs;
using ServerPool.Application.Interfaces;
using ServerPool.Application.Models;

namespace ServerPool.Application.Services;

public class ServerService : IServerService
{
    private readonly IServerRepository _repository;
    private readonly ILogger<ServerService> _logger;

    public ServerService(IServerRepository repository, ILogger<ServerService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<ServerDto> AddServerAsync(AddServerRequest request, CancellationToken ct = default)
    {
        var server = new Server
        {
            Name = request.Name,
            OsName = request.OsName,
            RamGb = request.RamGb,
            DiskGb = request.DiskGb,
            CpuCores = request.CpuCores,
            Status = request.IsOn ? ServerStatus.Ready : ServerStatus.Off
        };

        await _repository.AddAsync(server, ct);
        _logger.LogInformation("Server {Name} added with status {Status}", server.Name, server.Status);
        return ToDto(server);
    }

    public async Task<List<ServerDto>> GetAvailableServersAsync(ServerFilterRequest filter, CancellationToken ct = default)
    {
        var servers = await _repository.GetAvailableAsync(filter, ct);
        return servers.Select(ToDto).ToList();
    }

    public async Task<RentResult> RentServerAsync(Guid id, string rentedBy, CancellationToken ct = default)
    {
        var result = await _repository.TryAcquireAsync(id, rentedBy, ct);

        if (result is null)
        {
            _logger.LogWarning("Rent failed for server {Id} by {User} — server not found or unavailable", id, rentedBy);
            throw new InvalidOperationException($"Server {id} is not available for rent.");
        }

        _logger.LogInformation("Server {Id} rented by {User}. Immediate={IsImmediate}", id, rentedBy, result.IsImmediate);
        return result;
    }

    public async Task ReleaseServerAsync(Guid id, CancellationToken ct = default)
    {
        var server = await _repository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Server {id} not found.");

        if (server.Status != ServerStatus.Rented && server.Status != ServerStatus.Booting)
            throw new InvalidOperationException($"Server {id} is not rented (current status: {server.Status}).");

        server.Status = ServerStatus.Off;
        server.RentedBy = null;
        server.RentedAt = null;
        server.BootStartedAt = null;

        await _repository.UpdateAsync(server, ct);
        _logger.LogInformation("Server {Id} released, status → Off", id);
    }

    public async Task<ServerStatusResponse> GetServerStatusAsync(Guid id, CancellationToken ct = default)
    {
        var server = await _repository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Server {id} not found.");

        return new ServerStatusResponse
        {
            Id = server.Id,
            Status = server.Status.ToString(),
            IsReady = server.Status == ServerStatus.Rented,
            RentedBy = server.RentedBy,
            RentedAt = server.RentedAt
        };
    }

    private static ServerDto ToDto(Server s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        OsName = s.OsName,
        RamGb = s.RamGb,
        DiskGb = s.DiskGb,
        CpuCores = s.CpuCores,
        Status = s.Status.ToString(),
        RentedBy = s.RentedBy
    };
}
