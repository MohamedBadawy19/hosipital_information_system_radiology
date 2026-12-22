using HospitalSystem.Models;

namespace HospitalSystem.ViewModels;

public class DoctorProfileViewModel
{
    public int DoctorId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    public string? Bio { get; set; }

    public IReadOnlyList<Appointment> Appointments { get; set; } = [];
}