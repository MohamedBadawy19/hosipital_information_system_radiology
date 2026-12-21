
using HospitalSystem.Data;
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class ContactMessageService : IContactMessageService
{
    private readonly AppDbContext _context;

    public ContactMessageService(AppDbContext context)
    {
        _context = context;
    }

    // Create and save a new contact message
    public async Task CreateAsync(ContactMessage message)
    {
        message.Name = message.Name.Trim();
        message.Email = message.Email.Trim().ToLowerInvariant();
        message.Subject = message.Subject.Trim();
        message.Message = message.Message.Trim();

        message.IsRead = false;

        _context.ContactMessages.Add(message);

        await _context.SaveChangesAsync();
    }

    // Retrieve all messages, newest first
    public async Task<IReadOnlyList<ContactMessage>> GetAllAsync()
    {
        return await _context.ContactMessages
            .AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
    }

    // Retrieve a message by its ID
    public async Task<ContactMessage?> GetByIdAsync(int messageId)
    {
        return await _context.ContactMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MessageId == messageId);
    }

    // Mark a message as read
    public async Task<bool> MarkAsReadAsync(int messageId)
    {
        var message = await _context.ContactMessages
            .FirstOrDefaultAsync(m => m.MessageId == messageId);

        if (message == null)
            return false;

        message.IsRead = true;

        await _context.SaveChangesAsync();

        return true;
    }
}
