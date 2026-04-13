namespace AdmissionApp.Models;

public class Specialty
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public List<Application> Applications { get; set; } = new();
}