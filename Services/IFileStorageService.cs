using Microsoft.AspNetCore.Http;

namespace HospitalSystem.Services;

public interface IFileStorageService
{
    Task<(string StoredName, string ContentType)> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
    string GetPath(string storedName);
    void Delete(string storedName);
}
