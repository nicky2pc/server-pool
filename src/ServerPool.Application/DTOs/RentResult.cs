using ServerPool.Application.Models;

namespace ServerPool.Application.DTOs;

public class RentResult
{
    public Server Server { get; set; } = null!;
    public bool IsImmediate { get; set; }
}
