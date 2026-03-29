using ServerPool.Application.DTOs;

namespace ServerPool.Application.Interfaces;

public interface IServerService
{
    Task<ServerDto> AddServerAsync(AddServerRequest request, CancellationToken ct = default);
    Task<List<ServerDto>> GetAvailableServersAsync(ServerFilterRequest filter, CancellationToken ct = default);
    Task<RentResult> RentServerAsync(Guid id, string rentedBy, CancellationToken ct = default);
    Task ReleaseServerAsync(Guid id, CancellationToken ct = default);
    Task<ServerStatusResponse> GetServerStatusAsync(Guid id, CancellationToken ct = default);
}
