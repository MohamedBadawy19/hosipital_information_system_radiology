
using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models;

public class Doctor
{
    public int DoctorId { get; set; }

    public int UserId { get; set; }

    // Doctor account
    public User User { get; set; } = null!;

    // Doctor information
    [Required]
    [StringLength(100)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Bio { get; set; }

    // Used for Google Calendar integration
    [StringLength(255)]
    public string? CalendarId { get; set; }

    // Navigation property
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
