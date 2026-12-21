using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models;

public class Patient
{
    public int PatientId { get; set; }
    public int? UserId { get; set; }
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "A user must be selected as the patient record creator.")]
    public int CreatedBy { get; set; }

    [Required(ErrorMessage = "Please enter the patient's full name.")]
    [StringLength(100, ErrorMessage = "The full name cannot be longer than 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the patient's date of birth.")]
    [DataType(DataType.Date)]
    [DateNotInFuture(ErrorMessage = "Please enter a valid date of birth that is not in the future.")]
    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Please enter a phone number.")]
    [StringLength(20, ErrorMessage = "The phone number cannot be longer than 20 characters.")]
    [RegularExpression(@"^[0-9+() -]{7,20}$", ErrorMessage = "Enter a phone number using digits, spaces, +, parentheses, or hyphens.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "The email cannot be longer than 150 characters.")]
    public string? Email { get; set; }

    [StringLength(255, ErrorMessage = "The photo path cannot be longer than 255 characters.")]
    public string? PhotoPath { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public User? CreatedByUser { get; set; }
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

public sealed class DateNotInFutureAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is not DateOnly dateOfBirth ||
        (dateOfBirth != default && dateOfBirth <= DateOnly.FromDateTime(DateTime.Today));
}
