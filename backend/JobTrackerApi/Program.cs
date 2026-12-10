using JobTracker.JobApplicationService.Hubs;
using JobTracker.JobApplicationService.Infrastructure.Persistence;
using JobTracker.JobDiscoveryService.Infrastructure.Persistence;
using JobTracker.JobTrackerApi;
using JobTracker.SharedKernel.Extensions;
using JobTracker.SharedKernel.Middleware;
using JobTracker.UserService.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog configuration
builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}"));

// Add all service infrastructures
builder.Services.AddInfrastructure(builder.Configuration);                    // UserService
builder.Services.AddJobApplicationInfrastructure(builder.Configuration);      // JobApplicationService
builder.Services.AddJobDiscoveryInfrastructure(builder.Configuration);        // JobDiscoveryService

// SignalR for JobApplicationService real-time updates
builder.Services.AddSignalR();

// Shared: CORS, Auth
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

var app = builder.Build();

// Pipeline
app.UseSerilogRequestLogging();

app.UseFrontendCors();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Job Tracker API v1");
        c.RoutePrefix = "swagger";
    });
}

// Health endpoints (no auth)
app.MapSharedHealthEndpoint();

// Auth middleware
app.UseAuthentication();
app.UseAuthorization();

// Map all service endpoints (unified)
app.MapAllServiceEndpoints();

app.Run();