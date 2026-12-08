using JobTracker.JobApplicationService.Application.Repositories;
using JobTracker.JobApplicationService.Contracts.JobApplications;
using MediatR;
using MongoDB.Driver;
using System.Text;

namespace JobTracker.JobApplicationService.Application.JobApplications;

public sealed class ExportJobApplicationsHandler(IJobApplicationRepository repository)
    : IRequestHandler<ExportJobApplicationsCommand, ExportJobApplicationsResponse>
{
    public async Task<ExportJobApplicationsResponse> Handle(ExportJobApplicationsCommand request, CancellationToken cancellationToken)
    {
        // Get all applications without pagination for export
        var filter = BuildFilter(request.UserId, request.SearchTerm, request.Status, request.Company, request.FromDate, request.ToDate);

        var applications = await repository.GetAllForExportAsync(filter, cancellationToken);

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var fileName = $"job-applications-{timestamp}";
        byte[] content;
        string contentType;

        switch (request.Format)
        {
            case ExportFormat.Csv:
                content = GenerateCsv(applications);
                contentType = "text/csv";
                fileName += ".csv";
                break;
            case ExportFormat.Json:
                content = GenerateJson(applications);
                contentType = "application/json";
                fileName += ".json";
                break;
            case ExportFormat.Excel:
                content = GenerateCsv(applications); // CSV can be opened in Excel
                contentType = "text/csv";
                fileName += ".csv";
                break;
            default:
                content = GenerateCsv(applications);
                contentType = "text/csv";
                fileName += ".csv";
                break;
        }

        return new ExportJobApplicationsResponse(fileName, contentType, content);
    }

    private static byte[] GenerateCsv(IReadOnlyList<JobApplicationService.Domain.Entities.JobApplication> applications)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Company,Role,Source,Status,Applied On,URL,Notes,Reminder At,Created At,Modified At");

        // Data rows
        foreach (var app in applications)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                EscapeCsv(app.Company),
                EscapeCsv(app.Role),
                EscapeCsv(app.Source),
                EscapeCsv(app.Status),
                app.AppliedOn.ToString("yyyy-MM-dd"),
                EscapeCsv(app.Url),
                EscapeCsv(app.Notes),
                app.ReminderAt?.ToString("yyyy-MM-dd HH:mm") ?? "",
                app.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                app.ModifiedAt.ToString("yyyy-MM-dd HH:mm")
            }));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static byte[] GenerateJson(IReadOnlyList<JobApplicationService.Domain.Entities.JobApplication> applications)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(applications, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });
        return Encoding.UTF8.GetBytes(json);
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        var escaped = value.Replace("\"", "\"\"");
        if (escaped.Contains(",") || escaped.Contains("\"") || escaped.Contains("\n") || escaped.Contains("\r"))
        {
            return $"\"{escaped}\"";
        }
        return escaped;
    }

    private static FilterDefinition<JobApplicationService.Domain.Entities.JobApplication> BuildFilter(
        string userId,
        string? searchTerm,
        string? status,
        string? company,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var builder = Builders<JobApplicationService.Domain.Entities.JobApplication>.Filter;
        var filters = new List<FilterDefinition<JobApplicationService.Domain.Entities.JobApplication>>
        {
            builder.Eq(a => a.UserId, userId)
        };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchFilter = builder.Or(
                builder.Regex(a => a.Company, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                builder.Regex(a => a.Role, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                builder.Regex(a => a.Notes, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i"))
            );
            filters.Add(searchFilter);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filters.Add(builder.Eq(a => a.Status, status));
        }

        if (!string.IsNullOrWhiteSpace(company))
        {
            filters.Add(builder.Regex(a => a.Company, new MongoDB.Bson.BsonRegularExpression(company, "i")));
        }

        if (fromDate.HasValue)
        {
            filters.Add(builder.Gte(a => a.AppliedOn, fromDate.Value));
        }

        if (toDate.HasValue)
        {
            filters.Add(builder.Lte(a => a.AppliedOn, toDate.Value));
        }

        return builder.And(filters);
    }
}