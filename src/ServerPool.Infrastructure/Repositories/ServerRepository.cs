using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServerPool.Application.DTOs;
using ServerPool.Application.Interfaces;
using ServerPool.Application.Models;
using ServerPool.Infrastructure.Data;

namespace ServerPool.Infrastructure.Repositories;

public class ServerRepository : IServerRepository
{
    private readonly AppDbContext _context;

    public ServerRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Server?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Servers.FindAsync(new object[] { id }, ct);

    public async Task<List<Server>> GetAvailableAsync(ServerFilterRequest filter, CancellationToken ct = default)
    {
        var query = _context.Servers.Where(s => s.Status == ServerStatus.Off || s.Status == ServerStatus.Ready);

        if (filter.MinRamGb.HasValue)
            query = query.Where(s => s.RamGb >= filter.MinRamGb.Value);
        if (filter.MinDiskGb.HasValue)
            query = query.Where(s => s.DiskGb >= filter.MinDiskGb.Value);
        if (filter.MinCpuCores.HasValue)
            query = query.Where(s => s.CpuCores >= filter.MinCpuCores.Value);
        if (!string.IsNullOrWhiteSpace(filter.OsName))
            query = query.Where(s => EF.Functions.ILike(s.OsName, $"%{filter.OsName}%"));

        return await query.ToListAsync(ct);
    }

    public async Task AddAsync(Server server, CancellationToken ct = default)
    {
        _context.Servers.Add(server);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Server server, CancellationToken ct = default)
    {
        _context.Servers.Update(server);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<RentResult?> TryAcquireAsync(Guid id, string rentedBy, CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var server = await _context.Servers
                .FromSqlRaw("SELECT * FROM \"Servers\" WHERE \"Id\" = {0} FOR UPDATE NOWAIT", id)
                .FirstOrDefaultAsync(ct);

            if (server is null)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }

            if (server.Status != ServerStatus.Ready && server.Status != ServerStatus.Off)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }

            bool isImmediate = server.Status == ServerStatus.Ready;

            if (isImmediate)
            {
                server.Status = ServerStatus.Rented;
                server.RentedAt = DateTime.UtcNow;
                server.RentedBy = rentedBy;
            }
            else
            {
                server.Status = ServerStatus.Booting;
                server.BootStartedAt = DateTime.UtcNow;
                server.RentedBy = rentedBy;
            }

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new RentResult { Server = server, IsImmediate = isImmediate };
        }
        catch (Npgsql.PostgresException pgEx) when (pgEx.SqlState == "55P03")
        {
            await transaction.RollbackAsync(ct);
            return null;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
