namespace ServerPool.Application.Models;

public class Server
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string OsName { get; set; } = string.Empty;
    public int RamGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
    public ServerStatus Status { get; set; }
    public DateTime? BootStartedAt { get; set; }
    public DateTime? RentedAt { get; set; }
    public string? RentedBy { get; set; }
}
