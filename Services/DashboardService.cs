using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed class DashboardService(AppDbContext db) : IDashboardService
{
    public async Task<DashboardViewModel> GetAsync(CancellationToken cancellationToken = default)
    {
        var statusCounts = await db.Appointments.AsNoTracking().GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync(cancellationToken);
        var scanCounts = await db.ScanRequests.AsNoTracking().GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync(cancellationToken);
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
        var visits = await db.Visits.AsNoTracking().Where(x => x.VisitDate >= start)
            .GroupBy(x => new { x.VisitDate.Year, x.VisitDate.Month })
            .Select(x => new { x.Key.Year, x.Key.Month, Count = x.Count() }).ToListAsync(cancellationToken);
        return new DashboardViewModel
        {
            PatientCount = await db.Patients.CountAsync(cancellationToken),
            UnreadMessageCount = await db.ContactMessages.CountAsync(x => !x.IsRead, cancellationToken),
            AppointmentsByStatus = statusCounts.ToDictionary(x => x.Status.ToString(), x => x.Count),
            ScanRequestsByStatus = scanCounts.ToDictionary(x => x.Status.ToString(), x => x.Count),
            CompletedVisitsByMonth = Enumerable.Range(0, 12).Select(offset => start.AddMonths(offset))
                .Select(month => new MonthlyVisitCount(month.ToString("MMM yyyy"), visits.FirstOrDefault(x => x.Year == month.Year && x.Month == month.Month)?.Count ?? 0)).ToList()
        };
    }
}
