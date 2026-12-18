namespace HospitalSystem.Models;

public class Appointment
{
    public int AppointmentId { get; set; }

    // Navigation properties
    public ICollection<Visit> Visits { get; set; }
        = new List<Visit>();
}