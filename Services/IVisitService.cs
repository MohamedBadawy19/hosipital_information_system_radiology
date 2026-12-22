using HospitalSystem.Models;

namespace HospitalSystem.Services;

// doctorUserId: the signed-in doctor's UserId, or null for Staff/Admin.
public interface IVisitService
{
    Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId);
    Task<IReadOnlyList<Visit>> GetPatientHistoryForDoctorAsync(int patientId, int userId);
    Task<bool> CanDoctorAccessPatientAsync(int patientId, int userId);
    Task<Visit?> GetByIdAsync(int visitId, int? doctorUserId);
    Task<Appointment?> GetAppointmentForVisitAsync(int appointmentId, int? doctorUserId);
    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(int? doctorUserId);
    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync();

    // These return null on success, otherwise the reason for the failure.
    Task<string?> CreateAsync(Visit visit, int? doctorUserId);
    Task<string?> UpdateAsync(Visit visit, int? doctorUserId);
    Task<string?> DeleteAsync(int visitId, int? doctorUserId);
}
