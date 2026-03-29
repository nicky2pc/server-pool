using Microsoft.EntityFrameworkCore;
using ServerPool.Application.Models;

namespace ServerPool.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Server> Servers => Set<Server>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Server>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.Property(s => s.OsName).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Status).HasConversion<string>();
        });
    }
}
