using HospitalSystem.Models;
using HospitalSystem.Security;
using Microsoft.AspNetCore.Http;

namespace HospitalSystem.Services;

public interface IPatientFileService
{
    Task<(PatientFile? File, string? Error)> UploadAsync(int patientId, int? scanRequestId, FileCategory category, IFormFile? file, CurrentUser who, CancellationToken cancellationToken = default);
    Task<PatientFile?> FindForDownloadAsync(int fileId, CurrentUser who, CancellationToken cancellationToken = default);
}
