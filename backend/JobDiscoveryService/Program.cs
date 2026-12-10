using JobTracker.JobDiscoveryService.Endpoints;
using JobTracker.JobDiscoveryService.Infrastructure.Persistence;
using JobTracker.SharedKernel.Extensions;
using JobTracker.SharedKernel.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();
builder.Services.AddJobDiscoveryInfrastructure(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

var app = builder.Build();

app.UseFrontendCors();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapSharedHealthEndpoint();
app.MapJobDiscoveryEndpoints();

app.Run();