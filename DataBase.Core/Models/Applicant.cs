namespace AdmissionApp.Models;

using Microsoft.EntityFrameworkCore;

public class Applicant
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PassportSeries { get; set; } = string.Empty;
    public string PassportNumber { get; set; } = string.Empty;

    public string EducationLevel { get; set; } = "11";

    public int Grade1 { get; set; } = 5;
    public int Grade2 { get; set; } = 5;
    public int Grade3 { get; set; } = 5;
    public int Grade4 { get; set; } = 5;
    public int Grade5 { get; set; } = 5;

    [Precision(5, 2)]
    public decimal AvgScore { get; set; }

    public string PassportScan { get; set; } = string.Empty;
    public string AttestatScan { get; set; } = string.Empty;
    public string Photo { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Application> Applications { get; set; } = new();
}