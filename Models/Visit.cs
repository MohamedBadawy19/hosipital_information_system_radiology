using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models;

public class Visit
{
    public int VisitId { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required]
    public int DoctorId { get; set; }

    public int? AppointmentId { get; set; }

    [Required]
    public DateTime VisitDate { get; set; }

    [Required]
    [StringLength(50)]
    public string VisitType { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Outcome { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public Patient? Patient { get; set; }

    public Doctor? Doctor { get; set; }

    public Appointment? Appointment { get; set; }
}