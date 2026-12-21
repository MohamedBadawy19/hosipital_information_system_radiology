namespace HospitalSystem.Models.ViewModels;

public sealed class DashboardViewModel
{
    public int PatientCount { get; init; }
    public int UnreadMessageCount { get; init; }
    public IReadOnlyDictionary<string, int> AppointmentsByStatus { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> ScanRequestsByStatus { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<MonthlyVisitCount> CompletedVisitsByMonth { get; init; } = [];
}

public sealed record MonthlyVisitCount(string Month, int Count);
