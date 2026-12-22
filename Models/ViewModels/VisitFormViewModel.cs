using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Models.ViewModels;

public class VisitFormViewModel
{
    public int VisitId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public int? AppointmentId { get; set; }

    // Display only
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }

    [Required(ErrorMessage = "Please enter the visit date.")]
    public DateTime VisitDate { get; set; }

    [Required(ErrorMessage = "Please enter the visit type.")]
    [StringLength(50, ErrorMessage = "Visit type cannot exceed 50 characters.")]
    public string VisitType { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Outcome cannot exceed 1000 characters.")]
    public string? Outcome { get; set; }

    public string? Notes { get; set; }

    public List<SelectListItem> Patients { get; set; } = new();
    public List<SelectListItem> Doctors { get; set; } = new();
}
