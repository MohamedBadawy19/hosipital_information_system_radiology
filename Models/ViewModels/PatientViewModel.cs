
namespace HospitalSystem.Models.ViewModels;

//This represents a single patient record with only the necessary properties for display in a list.
public class PatientViewModel
{
    public int PatientId { get; set; }

    public string FullName { get; set; } = "";

    public DateOnly DateOfBirth { get; set; }

    public string Phone { get; set; } = "";
    public string? PhotoPath { get; set; }
}
