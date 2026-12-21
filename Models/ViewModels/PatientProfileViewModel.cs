using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

//For displaying the patient profile with their information, including their visits. 
public class PatientProfileViewModel
{
    public Patient Patient { get; set; } = null!;

    public IReadOnlyList<Visit> Visits { get; set; } = Array.Empty<Visit>();

    public IReadOnlyList<ScanRequest> Scans { get; set; } = Array.Empty<ScanRequest>();
}