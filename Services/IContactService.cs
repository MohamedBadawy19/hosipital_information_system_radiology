using HospitalSystem.Models;

namespace HospitalSystem.Services;

public interface IContactService
{
    Task SubmitAsync(ContactMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContactMessage>> GetMessagesAsync(CancellationToken cancellationToken = default);
    Task<bool> MarkReadAsync(int id, CancellationToken cancellationToken = default);
}
