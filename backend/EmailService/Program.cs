using JobTracker.EmailService;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddSingleton<EmailTemplateRenderer>();
builder.Services.AddHostedService<EmailConsumerWorker>();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.MapHealthChecks("/health");
await app.RunAsync();
