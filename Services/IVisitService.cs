namespace HospitalSystem.Models;


public interface IVisitService
{
    // General visit operations (Staff and Admin)
    Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId);

    Task<Visit?> GetByIdAsync(int visitId);

    Task<bool> CreateAsync(Visit visit);

    Task<bool> UpdateAsync(Visit visit);

    Task<bool> DeleteAsync(int visitId);

    // Dropdown data
    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync();

    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync();

    Task<IReadOnlyList<Appointment>> GetAppointmentsForSelectionAsync();

    Task<IReadOnlyList<Appointment>> GetAppointmentsForEditAsync(
        int visitId);

    // Doctor-specific authorization
    Task<bool> CanDoctorAccessPatientAsync(
        int patientId, int userId);

    Task<IReadOnlyList<Visit>> GetPatientHistoryForDoctorAsync(
        int patientId, int userId);

    Task<Visit?> GetByIdForDoctorAsync(
        int visitId, int userId);

    Task<bool> CreateForDoctorAsync(
        Visit visit, int userId);

    Task<bool> UpdateForDoctorAsync(
        Visit visit, int userId);

    Task<bool> DeleteForDoctorAsync(
        int visitId, int userId);
    Task<IReadOnlyList<Patient>> GetPatientsForDoctorSelectionAsync(
    int userId);
}
