namespace HospitalSystem.Models;

public enum AppointmentStatus
{
    Booked = 1,
    Completed = 2,
    Cancelled = 3
}

public enum CalendarSyncStatus
{
    Pending = 1,
    Synced = 2,
    Failed = 3,
    NotConfigured = 4
}

public class Appointment
{
    public int AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Booked;
    public string Reason { get; set; } = string.Empty;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? CalendarEventId { get; set; }
    public CalendarSyncStatus CalendarSyncStatus { get; set; } = CalendarSyncStatus.Pending;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
