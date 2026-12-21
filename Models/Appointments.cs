namespace HospitalSystem.Models;

public class Appointment
{
    public int AppointmentId { get; set; }

    // Navigation properties
    public Visit? Visit { get; set; }

    public int PatientId { get; set; }

    public int DoctorId { get; set; }
}