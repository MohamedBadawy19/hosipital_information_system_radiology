namespace HospitalSystem.Models;
public class Doctor
{
    public int DoctorId { get; set; }

    public int UserId { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;

    public ICollection<Visit> Visits { get; set; }
        = new List<Visit>();
}