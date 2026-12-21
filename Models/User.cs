using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models;

//Every person who has an account in the system is represented by this model.
public class User
{
    public int UserId { get; set; }

    [Required(ErrorMessage = "Please choose a user role.")]
    [EnumDataType(typeof(UserRole), ErrorMessage = "The selected user role is not valid.")]
    public UserRole RoleId { get; set; }

    [Required(ErrorMessage = "Please enter the user's full name.")]
    [StringLength(100, ErrorMessage = "The full name cannot be longer than 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter an email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "The email cannot be longer than 150 characters.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A password hash is required.")]
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    
    //patient records created by this user:
    public ICollection<Patient> CreatedPatients { get; set; } = new List<Patient>();
    
    // Patient record belonging to this account, if the user is a patient.
    public Patient? PatientProfile { get; set; }
}
