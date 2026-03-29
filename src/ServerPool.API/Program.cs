using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using ServerPool.Application.Interfaces;
using ServerPool.Application.Services;
using ServerPool.Infrastructure.BackgroundServices;
using ServerPool.Infrastructure.Data;
using ServerPool.Infrastructure.Repositories;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File("logs/serverpool-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting ServerPool API");
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    builder.Services.AddScoped<IServerRepository, ServerRepository>();
    builder.Services.AddScoped<IServerService, ServerService>();
    builder.Services.AddScoped<DbSeeder>();
    builder.Services.AddHostedService<ServerStateWorker>();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "ServerPool API", Version = "v1" });
    });

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
        var seedPath = Path.Combine(AppContext.BaseDirectory, "servers.json");
        await seeder.SeedFromFileAsync(seedPath);
    }

    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
