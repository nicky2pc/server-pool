namespace ServerPool.Application.DTOs;

public class ServerFilterRequest
{
    public int? MinRamGb { get; set; }
    public int? MinDiskGb { get; set; }
    public int? MinCpuCores { get; set; }
    public string? OsName { get; set; }
}
