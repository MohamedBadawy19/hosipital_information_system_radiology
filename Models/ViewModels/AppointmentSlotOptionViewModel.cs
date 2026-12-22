namespace HospitalSystem.Models.ViewModels;

/// <summary>A bookable working-hour start time or a visible unavailable time.</summary>
public sealed record AppointmentSlotOptionViewModel(
    TimeOnly StartTime,
    bool IsAvailable,
    string Status);
