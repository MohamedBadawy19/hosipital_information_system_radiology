namespace HospitalSystem.Models;

public interface IVisitService
{
    Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId);

    Task<Visit?> GetByIdAsync(int visitId);

    Task<bool> CreateAsync(Visit visit);

    Task<bool> UpdateAsync(Visit visit);

    Task<bool> DeleteAsync(int visitId);

    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync();

    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync();

    Task<IReadOnlyList<Appointment>> GetAppointmentsForSelectionAsync();
}