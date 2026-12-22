
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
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
    public async Task<ContactInboxViewModel> GetAllAsync(int page = 1, int pageSize = 10)
    {
        var allowedPageSizes = new[] { 10, 25, 50, 100 };
        if (!allowedPageSizes.Contains(pageSize))
            pageSize = 10;

        var query = _context.ContactMessages.AsNoTracking();
        var totalCount = await query.CountAsync();
        var unreadCount = await query.CountAsync(message => !message.IsRead);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

        var messages = await query
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.MessageId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new ContactInboxViewModel
        {
            Messages = messages,
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            UnreadCount = unreadCount
        };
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
