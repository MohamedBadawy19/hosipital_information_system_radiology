using HospitalSystem.Data;
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed class ContactService(AppDbContext db, IAuditService audit) : IContactService
{
    public async Task SubmitAsync(ContactMessage message, CancellationToken cancellationToken = default)
    {
        message.Name = message.Name.Trim();
        message.Email = message.Email.Trim().ToLowerInvariant();
        message.Subject = message.Subject.Trim();
        message.Message = message.Message.Trim();
        message.CreatedAt = DateTime.Now;
        db.ContactMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(null, "submitted", "contact_message", message.MessageId, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<ContactMessage>> GetMessagesAsync(CancellationToken cancellationToken = default) =>
        await db.ContactMessages.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);

    public async Task<bool> MarkReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var message = await db.ContactMessages.FindAsync([id], cancellationToken);
        if (message is null) return false;
        message.IsRead = true;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
