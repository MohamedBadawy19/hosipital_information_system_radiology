using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models;

public class Patient
{
    public int PatientId { get; set; }

    //This is the foreign key (FK), it stores the ID of the staff member who registered the patient.

    [Required(ErrorMessage = "A user must be selected as the patient record creator.")]
    public int CreatedBy { get; set; }

    // The user account belonging to this patient.
    // Nullable because staff may register patients who do not have accounts.
    public int? UserId { get; set; }

    [Required(ErrorMessage = "Please enter the patient's full name.")]
    [StringLength(100, ErrorMessage = "The full name cannot be longer than 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the patient's date of birth.")]
    [DataType(DataType.Date)]
    [DateNotInFuture(ErrorMessage = "Please enter a valid date of birth that is not in the future.")]
    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Please enter a phone number.")]
    [StringLength(20, ErrorMessage = "The phone number cannot be longer than 20 characters.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "The email cannot be longer than 150 characters.")]
    public string? Email { get; set; }

    [StringLength(255, ErrorMessage = "The photo path cannot be longer than 255 characters.")]
    public string? PhotoPath { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    //This is a navigation property.
   // Instead of storing just an ID, it lets EF Core access the actual User object associated with the CreatedBy foreign key.
    
    public User? CreatedByUser { get; set; }

    // The account that owns this patient record.
    public User? UserAccount { get; set; }

    public ICollection<Visit> Visits { get; set; }
    = new List<Visit>();
}

public sealed class DateNotInFutureAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        return value is not DateOnly dateOfBirth ||
            (dateOfBirth != default && dateOfBirth <= DateOnly.FromDateTime(DateTime.Today));
    }
}
