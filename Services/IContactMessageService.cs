
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IContactMessageService
{
    // Save a new contact message
    Task CreateAsync(ContactMessage message);

    // Retrieve all messages
    Task<ContactInboxViewModel> GetAllAsync(int page = 1, int pageSize = 10);

    // Retrieve a specific message
    Task<ContactMessage?> GetByIdAsync(int messageId);

    // Mark a message as read
    Task<bool> MarkAsReadAsync(int messageId);
}
