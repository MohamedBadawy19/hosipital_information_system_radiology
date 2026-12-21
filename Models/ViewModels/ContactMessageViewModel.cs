
using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.ViewModels;

public class ContactMessageViewModel
{
    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a subject.")]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your message.")]
    [StringLength(4000, MinimumLength = 10,
        ErrorMessage = "Your message must be between 10 and 4000 characters.")]
    public string Message { get; set; } = string.Empty;

    // Hidden from real visitors; simple bots tend to fill every text field.
    public string? Website { get; set; }
}
