using HospitalSystem.Models;

namespace HospitalSystem.Models.ViewModels;

public sealed class ScanRequestListViewModel
{
    public IReadOnlyList<ScanRequestListItemViewModel> Items { get; init; } = [];
    public ScanStatus? Status { get; init; }
    public int? PatientId { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; } = 25;
    public int TotalCount { get; init; }
    public int TotalPages => TotalCount == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}

public sealed class ScanRequestListItemViewModel
{
    public int ScanRequestId { get; init; }
    public string? PatientName { get; init; }
    public string Modality { get; init; } = string.Empty;
    public string BodyPart { get; init; } = string.Empty;
    public ScanStatus Status { get; init; }
    public DateTime RequestedAt { get; init; }
}
