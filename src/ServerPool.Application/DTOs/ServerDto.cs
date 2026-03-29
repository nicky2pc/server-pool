namespace ServerPool.Application.DTOs;

public class ServerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OsName { get; set; } = string.Empty;
    public int RamGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RentedBy { get; set; }
}
