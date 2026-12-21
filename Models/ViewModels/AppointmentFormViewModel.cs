using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

public sealed class AppointmentFormViewModel
{
    public int AppointmentId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a patient.")]
    public int PatientId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a doctor.")]
    public int DoctorId { get; set; }
    [Required, DataType(DataType.Date)]
    public DateOnly Date { get; set; }
    [Required]
    public TimeOnly StartTime { get; set; }
    [Required, StringLength(500)]
    public string Reason { get; set; } = string.Empty;
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Patients { get; set; } = [];
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Doctors { get; set; } = [];
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Slots { get; set; } = [];
}
