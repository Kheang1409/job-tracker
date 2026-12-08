using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Domain.Entities;

namespace JobTracker.UserService.Infrastructure.Services;

public class AIApplicationDocumentService : IAIApplicationDocumentService
{
    public async Task<(string Content, string OriginalContent, string ModelUsed, int TokensUsed)> GenerateDocumentAsync(
        string documentType,
        ApprovedProfileData profileData,
        string jobDescription,
        string companyName,
        string roleTitle,
        string? customInstructions = null)
    {
        // Simulate AI processing time
        await Task.Delay(3000);

        // In production, this would call an AI service (OpenAI, Azure OpenAI, etc.)
        // For now, generate a mock tailored document based on the profile and job description

        var content = documentType.Equals("resume", StringComparison.OrdinalIgnoreCase)
            ? GenerateTailoredResume(profileData, jobDescription, companyName, roleTitle, customInstructions)
            : GenerateCoverLetter(profileData, jobDescription, companyName, roleTitle, customInstructions);

        var originalContent = documentType.Equals("resume", StringComparison.OrdinalIgnoreCase)
            ? GenerateBaseResume(profileData)
            : GenerateBaseCoverLetter(profileData);

        return (content, originalContent, "gpt-4-turbo", 2500);
    }

    private string GenerateTailoredResume(ApprovedProfileData profile, string jobDescription, string companyName, string roleTitle, string? customInstructions)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine($"# {profile.FirstName} {profile.LastName}");
        sb.AppendLine($"{profile.Email} | {profile.Phone} | {profile.Location}");
        sb.AppendLine($"[LinkedIn]({profile.Links.FirstOrDefault(l => l.Type == "LinkedIn")?.Url ?? "#"}) | [GitHub]({profile.Links.FirstOrDefault(l => l.Type == "GitHub")?.Url ?? "#"})");
        sb.AppendLine();

        sb.AppendLine("## Professional Summary");
        sb.AppendLine(TailorSummary(profile.Summary, jobDescription, roleTitle));
        sb.AppendLine();

        sb.AppendLine("## Core Competencies");
        sb.AppendLine(string.Join(", ", GetRelevantSkills(profile.Skills, jobDescription)));
        sb.AppendLine();

        sb.AppendLine("## Professional Experience");
        foreach (var exp in profile.Experiences)
        {
            sb.AppendLine($"### {exp.Position} at {exp.Company}");
            sb.AppendLine($"{exp.Location} | {exp.StartDate} - {(exp.IsCurrent ? "Present" : exp.EndDate ?? "Present")}");
            sb.AppendLine();
            sb.AppendLine(exp.Description);
            sb.AppendLine();
            foreach (var bullet in exp.BulletPoints)
            {
                sb.AppendLine($"- {bullet}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("## Education");
        foreach (var edu in profile.Education)
        {
            sb.AppendLine($"**{edu.Degree} in {edu.FieldOfStudy}**");
            sb.AppendLine($"{edu.Institution}, {edu.Location} | {edu.StartDate} - {edu.EndDate ?? "Present"}");
            if (!string.IsNullOrWhiteSpace(edu.Gpa))
                sb.AppendLine($"GPA: {edu.Gpa}");
            sb.AppendLine();
        }

        if (profile.Certifications.Count > 0)
        {
            sb.AppendLine("## Certifications");
            foreach (var cert in profile.Certifications)
            {
                sb.AppendLine($"- **{cert.Name}** ({cert.Issuer}) - {cert.IssueDate}{(cert.ExpiryDate != null ? $" (Expires: {cert.ExpiryDate})" : "")}");
            }
            sb.AppendLine();
        }

        if (profile.Projects.Count > 0)
        {
            sb.AppendLine("## Projects");
            foreach (var proj in profile.Projects)
            {
                sb.AppendLine($"- **{proj.Name}**: {proj.Description}");
                if (proj.Technologies.Count > 0)
                    sb.AppendLine($"  Technologies: {string.Join(", ", proj.Technologies)}");
                if (!string.IsNullOrWhiteSpace(proj.Url))
                    sb.AppendLine($"  URL: {proj.Url}");
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    private string GenerateCoverLetter(ApprovedProfileData profile, string jobDescription, string companyName, string roleTitle, string? customInstructions)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine($"{profile.FirstName} {profile.LastName}");
        sb.AppendLine($"{profile.Email} | {profile.Phone} | {profile.Location}");
        sb.AppendLine($"Date: {DateTime.UtcNow:MMMM dd, yyyy}");
        sb.AppendLine();
        sb.AppendLine($"Hiring Manager");
        sb.AppendLine($"{companyName}");
        sb.AppendLine();
        sb.AppendLine($"Dear Hiring Manager,");
        sb.AppendLine();
        sb.AppendLine($"I am writing to express my strong interest in the {roleTitle} position at {companyName}. With my background in {string.Join(", ", profile.Skills.Take(3))} and {profile.Experiences.Count} years of professional experience, I am confident I can contribute significantly to your team.");
        sb.AppendLine();
        sb.AppendLine($"In my current role as {profile.Experiences.FirstOrDefault()?.Position ?? "Software Engineer"} at {profile.Experiences.FirstOrDefault()?.Company ?? "my current company"}, I have {profile.Experiences.FirstOrDefault()?.Description ?? "developed expertise in building scalable applications"}. This experience has honed my ability to deliver high-quality solutions that align with business objectives.");
        sb.AppendLine();
        sb.AppendLine($"What excites me about {companyName} is your commitment to innovation and excellence. I am particularly drawn to this role because it offers the opportunity to work on challenging problems while collaborating with a talented team.");
        sb.AppendLine();
        sb.AppendLine($"My technical expertise includes {string.Join(", ", profile.Skills.Take(5))}, and I am always eager to learn new technologies. I believe my combination of technical skills and collaborative mindset would make me a valuable addition to your team.");
        sb.AppendLine();
        sb.AppendLine($"Thank you for your time and consideration. I look forward to the opportunity to discuss how I can contribute to {companyName}'s continued success.");
        sb.AppendLine();
        sb.AppendLine($"Sincerely,");
        sb.AppendLine($"{profile.FirstName} {profile.LastName}");

        return sb.ToString();
    }

    private string GenerateBaseResume(ApprovedProfileData profile)
    {
        // Base resume without job-specific tailoring
        var sb = new System.Text.StringBuilder();

        sb.AppendLine($"# {profile.FirstName} {profile.LastName}");
        sb.AppendLine($"{profile.Email} | {profile.Phone} | {profile.Location}");
        sb.AppendLine();
        sb.AppendLine("## Professional Summary");
        sb.AppendLine(profile.Summary);
        sb.AppendLine();
        sb.AppendLine("## Core Competencies");
        sb.AppendLine(string.Join(", ", profile.Skills));
        sb.AppendLine();
        sb.AppendLine("## Professional Experience");
        foreach (var exp in profile.Experiences)
        {
            sb.AppendLine($"### {exp.Position} at {exp.Company}");
            sb.AppendLine($"{exp.Location} | {exp.StartDate} - {(exp.IsCurrent ? "Present" : exp.EndDate ?? "Present")}");
            sb.AppendLine(exp.Description);
            foreach (var bullet in exp.BulletPoints)
            {
                sb.AppendLine($"- {bullet}");
            }
            sb.AppendLine();
        }
        sb.AppendLine("## Education");
        foreach (var edu in profile.Education)
        {
            sb.AppendLine($"**{edu.Degree} in {edu.FieldOfStudy}** - {edu.Institution}");
        }

        return sb.ToString();
    }

    private string GenerateBaseCoverLetter(ApprovedProfileData profile)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine($"{profile.FirstName} {profile.LastName}");
        sb.AppendLine($"{profile.Email} | {profile.Phone} | {profile.Location}");
        sb.AppendLine($"Date: {DateTime.UtcNow:MMMM dd, yyyy}");
        sb.AppendLine();
        sb.AppendLine("Dear Hiring Manager,");
        sb.AppendLine();
        sb.AppendLine($"I am writing to express my interest in opportunities at your organization. With my background in {string.Join(", ", profile.Skills.Take(3))} and {profile.Experiences.Count} years of professional experience, I am confident I can contribute significantly to your team.");
        sb.AppendLine();
        sb.AppendLine($"In my current role as {profile.Experiences.FirstOrDefault()?.Position ?? "Software Engineer"} at {profile.Experiences.FirstOrDefault()?.Company ?? "my current company"}, I have {profile.Experiences.FirstOrDefault()?.Description ?? "developed expertise in building scalable applications"}.");
        sb.AppendLine();
        sb.AppendLine($"My technical expertise includes {string.Join(", ", profile.Skills.Take(5))}, and I am always eager to learn new technologies.");
        sb.AppendLine();
        sb.AppendLine($"Thank you for your time and consideration. I look forward to the opportunity to discuss how I can contribute to your team's success.");
        sb.AppendLine();
        sb.AppendLine($"Sincerely,");
        sb.AppendLine($"{profile.FirstName} {profile.LastName}");

        return sb.ToString();
    }

    private string TailorSummary(string originalSummary, string jobDescription, string roleTitle)
    {
        // Simple tailoring - in production, use AI
        return $"{originalSummary} Seeking to leverage expertise in {roleTitle} role at a forward-thinking organization.";
    }

    private List<string> GetRelevantSkills(List<string> allSkills, string jobDescription)
    {
        // Simple keyword matching - in production, use AI
        var jobKeywords = jobDescription.ToLowerInvariant();
        var relevant = allSkills.Where(s => jobKeywords.Contains(s.ToLowerInvariant())).ToList();

        // If no matches, return top skills
        if (relevant.Count == 0)
            return allSkills.Take(10).ToList();

        // Add some general skills if we have few matches
        if (relevant.Count < 5)
        {
            var additional = allSkills.Where(s => !relevant.Contains(s)).Take(5 - relevant.Count);
            relevant.AddRange(additional);
        }

        return relevant.Take(12).ToList();
    }
}