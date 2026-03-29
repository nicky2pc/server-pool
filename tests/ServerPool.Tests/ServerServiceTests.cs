using Moq;
using NUnit.Framework;
using Microsoft.Extensions.Logging;
using ServerPool.Application.DTOs;
using ServerPool.Application.Interfaces;
using ServerPool.Application.Models;
using ServerPool.Application.Services;

namespace ServerPool.Tests;

[TestFixture]
public class ServerServiceTests
{
    private Mock<IServerRepository> _repoMock = null!;
    private Mock<ILogger<ServerService>> _loggerMock = null!;
    private ServerService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repoMock = new Mock<IServerRepository>();
        _loggerMock = new Mock<ILogger<ServerService>>();
        _service = new ServerService(_repoMock.Object, _loggerMock.Object);
    }

    // ── AddServer ──────────────────────────────────────────────────────────

    [Test]
    public async Task AddServer_IsOn_True_SetsStatusReady()
    {
        var request = new AddServerRequest
        {
            Name = "srv-01", OsName = "Ubuntu 22.04",
            RamGb = 16, DiskGb = 500, CpuCores = 8, IsOn = true
        };
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Server>(), default)).Returns(Task.CompletedTask);

        var result = await _service.AddServerAsync(request);

        Assert.That(result.Status, Is.EqualTo("Ready"));
        _repoMock.Verify(r => r.AddAsync(It.Is<Server>(s => s.Status == ServerStatus.Ready), default), Times.Once);
    }

    [Test]
    public async Task AddServer_IsOn_False_SetsStatusOff()
    {
        var request = new AddServerRequest
        {
            Name = "srv-02", OsName = "Ubuntu 22.04",
            RamGb = 8, DiskGb = 200, CpuCores = 4, IsOn = false
        };
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Server>(), default)).Returns(Task.CompletedTask);

        var result = await _service.AddServerAsync(request);

        Assert.That(result.Status, Is.EqualTo("Off"));
    }

    // ── GetAvailableServers ────────────────────────────────────────────────

    [Test]
    public async Task GetAvailableServers_ReturnsFilteredList()
    {
        var servers = new List<Server>
        {
            new() { Id = Guid.NewGuid(), Name = "srv-01", OsName = "Ubuntu", RamGb = 16, DiskGb = 500, CpuCores = 8, Status = ServerStatus.Ready },
            new() { Id = Guid.NewGuid(), Name = "srv-02", OsName = "Windows", RamGb = 32, DiskGb = 1000, CpuCores = 16, Status = ServerStatus.Off }
        };
        var filter = new ServerFilterRequest();
        _repoMock.Setup(r => r.GetAvailableAsync(filter, default)).ReturnsAsync(servers);

        var result = await _service.GetAvailableServersAsync(filter);

        Assert.That(result.Count, Is.EqualTo(2));
    }

    // ── RentServer ─────────────────────────────────────────────────────────

    [Test]
    public async Task RentServer_ReadyServer_ReturnsIsImmediateTrue()
    {
        var serverId = Guid.NewGuid();
        var rentedServer = new Server { Id = serverId, Status = ServerStatus.Rented, RentedBy = "user1", RentedAt = DateTime.UtcNow };
        var rentResult = new RentResult { Server = rentedServer, IsImmediate = true };

        _repoMock.Setup(r => r.TryAcquireAsync(serverId, "user1", default)).ReturnsAsync(rentResult);

        var result = await _service.RentServerAsync(serverId, "user1");

        Assert.That(result.IsImmediate, Is.True);
        Assert.That(result.Server.Status, Is.EqualTo(ServerStatus.Rented));
    }

    [Test]
    public async Task RentServer_OffServer_ReturnsIsImmediateFalse()
    {
        var serverId = Guid.NewGuid();
        var bootingServer = new Server { Id = serverId, Status = ServerStatus.Booting, RentedBy = "user1", BootStartedAt = DateTime.UtcNow };
        var rentResult = new RentResult { Server = bootingServer, IsImmediate = false };

        _repoMock.Setup(r => r.TryAcquireAsync(serverId, "user1", default)).ReturnsAsync(rentResult);

        var result = await _service.RentServerAsync(serverId, "user1");

        Assert.That(result.IsImmediate, Is.False);
        Assert.That(result.Server.Status, Is.EqualTo(ServerStatus.Booting));
    }

    [Test]
    public async Task RentServer_UnavailableServer_ThrowsInvalidOperationException()
    {
        var serverId = Guid.NewGuid();
        _repoMock.Setup(r => r.TryAcquireAsync(serverId, "user1", default)).ReturnsAsync((RentResult?)null);

        Assert.ThrowsAsync<InvalidOperationException>(() => _service.RentServerAsync(serverId, "user1"));
    }

    // ── ReleaseServer ──────────────────────────────────────────────────────

    [Test]
    public async Task ReleaseServer_RentedServer_SetsStatusOff()
    {
        var serverId = Guid.NewGuid();
        var server = new Server { Id = serverId, Status = ServerStatus.Rented, RentedBy = "user1", RentedAt = DateTime.UtcNow };

        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync(server);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Server>(), default)).Returns(Task.CompletedTask);

        await _service.ReleaseServerAsync(serverId);

        _repoMock.Verify(r => r.UpdateAsync(It.Is<Server>(s =>
            s.Status == ServerStatus.Off &&
            s.RentedBy == null &&
            s.RentedAt == null), default), Times.Once);
    }

    [Test]
    public async Task ReleaseServer_NotRented_ThrowsInvalidOperationException()
    {
        var serverId = Guid.NewGuid();
        var server = new Server { Id = serverId, Status = ServerStatus.Ready };

        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync(server);

        Assert.ThrowsAsync<InvalidOperationException>(() => _service.ReleaseServerAsync(serverId));
    }

    [Test]
    public async Task ReleaseServer_BootingServer_SetsStatusOff()
    {
        var serverId = Guid.NewGuid();
        var server = new Server { Id = serverId, Status = ServerStatus.Booting, RentedBy = "user1", BootStartedAt = DateTime.UtcNow };

        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync(server);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Server>(), default)).Returns(Task.CompletedTask);

        await _service.ReleaseServerAsync(serverId);

        _repoMock.Verify(r => r.UpdateAsync(It.Is<Server>(s =>
            s.Status == ServerStatus.Off &&
            s.RentedBy == null &&
            s.BootStartedAt == null), default), Times.Once);
    }

    [Test]
    public async Task ReleaseServer_NotFound_ThrowsKeyNotFoundException()
    {
        var serverId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync((Server?)null);

        Assert.ThrowsAsync<KeyNotFoundException>(() => _service.ReleaseServerAsync(serverId));
    }

    // ── GetServerStatus ────────────────────────────────────────────────────

    [Test]
    public async Task GetServerStatus_RentedServer_IsReadyTrue()
    {
        var serverId = Guid.NewGuid();
        var server = new Server { Id = serverId, Status = ServerStatus.Rented, RentedBy = "user1", RentedAt = DateTime.UtcNow };

        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync(server);

        var result = await _service.GetServerStatusAsync(serverId);

        Assert.That(result.IsReady, Is.True);
        Assert.That(result.Status, Is.EqualTo("Rented"));
    }

    [Test]
    public async Task GetServerStatus_BootingServer_IsReadyFalse()
    {
        var serverId = Guid.NewGuid();
        var server = new Server { Id = serverId, Status = ServerStatus.Booting, RentedBy = "user1" };

        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync(server);

        var result = await _service.GetServerStatusAsync(serverId);

        Assert.That(result.IsReady, Is.False);
        Assert.That(result.Status, Is.EqualTo("Booting"));
    }

    [Test]
    public async Task GetServerStatus_NotFound_ThrowsKeyNotFoundException()
    {
        var serverId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(serverId, default)).ReturnsAsync((Server?)null);

        Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetServerStatusAsync(serverId));
    }
}
