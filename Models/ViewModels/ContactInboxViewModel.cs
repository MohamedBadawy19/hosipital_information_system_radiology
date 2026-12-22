using HospitalSystem.Models;

namespace HospitalSystem.Models.ViewModels;

public sealed class ContactInboxViewModel
{
    public IReadOnlyList<ContactMessage> Messages { get; init; } = [];
    public int CurrentPage { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int UnreadCount { get; init; }
    public int TotalPages => TotalCount == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
