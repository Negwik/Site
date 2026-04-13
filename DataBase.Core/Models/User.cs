namespace AdmissionApp.Models;

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string FullName => $"{FirstName} {MiddleName} {LastName}".Trim();

    public string Role { get; set; } = "Абитуриент";
    public bool IsActive { get; set; } = true;
    public int? ApplicantId { get; set; }
    public Applicant? Applicant { get; set; }
}