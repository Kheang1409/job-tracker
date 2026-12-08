namespace JobTracker.JobApplicationService.Contracts.JobApplications;

public sealed record ExportJobApplicationsRequest(
    string? SearchTerm = null,
    string? Status = null,
    string? Company = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    ExportFormat Format = ExportFormat.Csv);

public enum ExportFormat
{
    Csv,
    Json,
    Excel
}

public sealed record ExportJobApplicationsResponse(
    string FileName,
    string ContentType,
    byte[] Content);