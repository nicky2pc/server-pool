namespace ServerPool.Application.DTOs;

public class AddServerRequest
{
    public string Name { get; set; } = string.Empty;
    public string OsName { get; set; } = string.Empty;
    public int RamGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
    public bool IsOn { get; set; }
}
