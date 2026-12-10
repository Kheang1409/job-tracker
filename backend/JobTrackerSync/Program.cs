using JobTracker.JobDiscoveryService.Infrastructure.Persistence;
using JobTracker.SharedKernel.Extensions;
using Serilog;

// Configure Serilog globally (simpler for Worker service)
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting Job Tracker Sync Worker");

    var builder = Host.CreateApplicationBuilder(args);

    // Add only JobDiscovery infrastructure (for sync background service)
    builder.Services.AddJobDiscoveryInfrastructure(builder.Configuration);

    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}