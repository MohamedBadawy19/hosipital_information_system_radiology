
using HospitalSystem.Models;

namespace HospitalSystem.Services;

public interface IContactMessageService
{
    // Save a new contact message
    Task CreateAsync(ContactMessage message);

    // Retrieve all messages
    Task<IReadOnlyList<ContactMessage>> GetAllAsync();

    // Retrieve a specific message
    Task<ContactMessage?> GetByIdAsync(int messageId);

    // Mark a message as read
    Task<bool> MarkAsReadAsync(int messageId);
}
