
using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.ViewModels;

public class DoctorProfileEditViewModel
{
    [Required(ErrorMessage = "Specialty is required.")]
    [StringLength(100, ErrorMessage = "Specialty cannot exceed 100 characters.")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Biography cannot exceed 2000 characters.")]
    public string? Bio { get; set; }

    [StringLength(255, ErrorMessage = "Calendar ID cannot exceed 255 characters.")]
    public string? CalendarId { get; set; }
}
