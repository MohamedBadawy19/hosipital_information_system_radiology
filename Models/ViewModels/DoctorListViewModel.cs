namespace HospitalSystem.ViewModels;

public sealed class DoctorListViewModel
{
    public IReadOnlyList<DoctorProfileViewModel> Doctors { get; init; } = [];
    public string? Search { get; init; }
    public int CurrentPage { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => TotalCount == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
