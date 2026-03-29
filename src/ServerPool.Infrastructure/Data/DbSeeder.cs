using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ServerPool.Application.Models;

namespace ServerPool.Infrastructure.Data;

public class DbSeeder
{
    private readonly AppDbContext _context;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(AppDbContext context, ILogger<DbSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedFromFileAsync(string filePath, CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogInformation("Seed file not found at {Path}, skipping", filePath);
            return;
        }

        var json = await File.ReadAllTextAsync(filePath, ct);
        var seedItems = JsonSerializer.Deserialize<List<SeedServer>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (seedItems is null || seedItems.Count == 0) return;

        int added = 0;
        foreach (var item in seedItems)
        {
            bool exists = await _context.Servers.AnyAsync(s => s.Name == item.Name, ct);
            if (exists) continue;

            _context.Servers.Add(new Server
            {
                Name = item.Name,
                OsName = item.OsName,
                RamGb = item.RamGb,
                DiskGb = item.DiskGb,
                CpuCores = item.CpuCores,
                Status = Enum.Parse<ServerStatus>(item.Status)
            });
            added++;
        }

        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("Seeded {Count} servers from {Path}", added, filePath);
    }

    private class SeedServer
    {
        public string Name { get; set; } = string.Empty;
        public string OsName { get; set; } = string.Empty;
        public int RamGb { get; set; }
        public int DiskGb { get; set; }
        public int CpuCores { get; set; }
        public string Status { get; set; } = "Off";
    }
}
