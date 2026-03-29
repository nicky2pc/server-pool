namespace ServerPool.Application.DTOs;

public class ServerStatusResponse
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsReady { get; set; }
    public string? RentedBy { get; set; }
    public DateTime? RentedAt { get; set; }
}
