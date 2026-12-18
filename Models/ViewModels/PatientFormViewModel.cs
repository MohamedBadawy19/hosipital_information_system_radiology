using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

// Used by the Create and Edit forms (not the database model, so users cannot post fields like CreatedBy).
// Holds patient information submitted through the patient registration or editing form.

public class PatientFormViewModel
{
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Please enter the patient's full name.")]
    [StringLength(100, ErrorMessage = "The full name cannot be longer than 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the patient's date of birth.")]
    [DataType(DataType.Date)]
    [DateNotInFuture(ErrorMessage = "Date of birth cannot be in the future.")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Please enter a phone number.")]
    [StringLength(20, ErrorMessage = "The phone number cannot be longer than 20 characters.")]
    [RegularExpression(@"^[0-9+\s()\-]{7,20}$", ErrorMessage = "Please enter a valid phone number.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "The email cannot be longer than 150 characters.")]
    public string? Email { get; set; }

    public string? ExistingPhotoPath { get; set; }   // shown on the Edit page
    public IFormFile? Photo { get; set; }            // uploaded file (saved by Member 5's service)
}