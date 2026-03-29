using ServerPool.Application.DTOs;
using ServerPool.Application.Models;

namespace ServerPool.Application.Interfaces;

public interface IServerRepository
{
    Task<Server?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Server>> GetAvailableAsync(ServerFilterRequest filter, CancellationToken ct = default);
    Task AddAsync(Server server, CancellationToken ct = default);
    Task UpdateAsync(Server server, CancellationToken ct = default);
    Task<RentResult?> TryAcquireAsync(Guid id, string rentedBy, CancellationToken ct = default);
}
