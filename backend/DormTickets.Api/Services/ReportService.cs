using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class ReportService : IReportService
{
    // Status values are stored as strings in vw_TicketReport.
    private const string Closed = "Closed";
    private const string Rejected = "Rejected";
    private const string Assigned = "Assigned";
    private const string InProgress = "InProgress";
    private const string Resolved = "Resolved";

    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ReportSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var byStatus = await _db.TicketReport
            .GroupBy(r => r.Status)
            .Select(g => new StatusCountDto(g.Key, g.Count()))
            .OrderBy(s => s.Status)
            .ToListAsync(ct);

        var byBuilding = await _db.TicketReport
            .GroupBy(r => r.BuildingName)
            .Select(g => new BuildingReportDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Status != Closed && r.Status != Rejected),
                g.Count(r => r.Status == Closed)))
            .OrderBy(b => b.BuildingName)
            .ToListAsync(ct);

        var byCategory = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryReportDto(
                c.Name,
                c.Tickets.Count(),
                AppDbContext.AvgResolutionHours(c.Id)))
            .ToListAsync(ct);

        var byStaff = await _db.TicketReport
            .Where(r => r.AssigneeName != null)
            .GroupBy(r => r.AssigneeName!)
            .Select(g => new StaffReportDto(
                g.Key,
                g.Count(r => r.Status == Assigned || r.Status == InProgress),
                g.Count(r => r.Status == Resolved || r.Status == Closed)))
            .OrderBy(s => s.AssigneeName)
            .ToListAsync(ct);

        return new ReportSummaryDto(byStatus.Sum(s => s.Count), byStatus, byBuilding, byCategory, byStaff);
    }

    public async Task<List<TicketReportRowDto>> GetRowsAsync(
        int? buildingId, int? categoryId, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = _db.TicketReport.AsQueryable();

        if (buildingId.HasValue)
            query = query.Where(r => r.BuildingId == buildingId.Value);
        if (categoryId.HasValue)
            query = query.Where(r => r.CategoryId == categoryId.Value);
        if (from.HasValue)
            query = query.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.CreatedAt <= to.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new TicketReportRowDto(
                r.TicketId, r.Title, r.Status, r.Priority, r.CreatedAt, r.ResolvedAt, r.ClosedAt,
                r.BuildingId, r.BuildingName, r.RoomNumber, r.CategoryId, r.CategoryName,
                r.ReporterName, r.AssigneeId, r.AssigneeName, r.ResolutionHours))
            .ToListAsync(ct);
    }
}
