namespace HospitalSystem.Models;
using HospitalSystem.Security;

public interface IVisitService
{
    Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId, CurrentUser who);

    Task<Visit?> GetByIdAsync(int visitId, CurrentUser who);

    Task<bool> CreateAsync(Visit visit, CurrentUser who);

    Task<bool> UpdateAsync(Visit visit, CurrentUser who);

    Task<bool> DeleteAsync(int visitId, CurrentUser who);

    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync();

    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync();

    Task<IReadOnlyList<Appointment>> GetAppointmentsForSelectionAsync();
}
