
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

    // OAuth refresh token protected with ASP.NET Core Data Protection.
    public string? GoogleRefreshTokenProtected { get; set; }

    [StringLength(255)]
    public string? GoogleCalendarEmail { get; set; }

    // Navigation property
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
