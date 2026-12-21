using HospitalSystem.Models;

namespace HospitalSystem.Models.ViewModels;

public sealed class PatientProfileViewModel
{
    public required Patient Patient { get; init; }
    public IReadOnlyList<Visit> Visits { get; init; } = [];
    public IReadOnlyList<Appointment> Appointments { get; init; } = [];
    public IReadOnlyList<ScanRequest> ScanRequests { get; init; } = [];
    public IReadOnlyList<PatientFile> Files { get; init; } = [];
}
