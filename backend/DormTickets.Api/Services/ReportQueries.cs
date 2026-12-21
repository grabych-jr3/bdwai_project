using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

/// <summary>
/// Report queries built as <see cref="IQueryable{T}"/> so they can be checked (ToQueryString) against the SQL Server
/// provider without a database. Ordering is always applied before the projection, because EF Core cannot translate
/// OrderBy over a record built from a GroupBy result.
/// </summary>
public static class ReportQueries
{
    // Status values are stored as strings in vw_TicketReport.
    private const string Closed = "Closed";
    private const string Rejected = "Rejected";
    private const string Assigned = "Assigned";
    private const string InProgress = "InProgress";
    private const string Resolved = "Resolved";

    public static IQueryable<StatusCountDto> ByStatus(IQueryable<TicketReportRow> rows) =>
        rows
            .GroupBy(r => r.Status)
            .OrderBy(g => g.Key)
            .Select(g => new StatusCountDto(g.Key, g.Count()));

    public static IQueryable<BuildingReportDto> ByBuilding(IQueryable<TicketReportRow> rows) =>
        rows
            .GroupBy(r => r.BuildingName)
            .OrderBy(g => g.Key)
            .Select(g => new BuildingReportDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Status != Closed && r.Status != Rejected),
                g.Count(r => r.Status == Closed)));

    public static IQueryable<CategoryReportDto> ByCategory(AppDbContext db) =>
        db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryReportDto(
                c.Name,
                c.Tickets.Count(),
                AppDbContext.AvgResolutionHours(c.Id)));

    public static IQueryable<StaffReportDto> ByStaff(IQueryable<TicketReportRow> rows) =>
        rows
            .Where(r => r.AssigneeName != null)
            .GroupBy(r => r.AssigneeName!)
            .OrderBy(g => g.Key)
            .Select(g => new StaffReportDto(
                g.Key,
                g.Count(r => r.Status == Assigned || r.Status == InProgress),
                g.Count(r => r.Status == Resolved || r.Status == Closed)));

    public static IQueryable<TicketReportRowDto> Rows(
        IQueryable<TicketReportRow> rows, int? buildingId, int? categoryId, DateTime? from, DateTime? to)
    {
        if (buildingId.HasValue)
            rows = rows.Where(r => r.BuildingId == buildingId.Value);
        if (categoryId.HasValue)
            rows = rows.Where(r => r.CategoryId == categoryId.Value);
        if (from.HasValue)
            rows = rows.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue)
            rows = rows.Where(r => r.CreatedAt <= to.Value);

        return rows
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new TicketReportRowDto(
                r.TicketId, r.Title, r.Status, r.Priority, r.CreatedAt, r.ResolvedAt, r.ClosedAt,
                r.BuildingId, r.BuildingName, r.RoomNumber, r.CategoryId, r.CategoryName,
                r.ReporterName, r.AssigneeId, r.AssigneeName, r.ResolutionHours));
    }

    public static IQueryable<MatrixAxisItemDto> BuildingAxis(AppDbContext db) =>
        db.Buildings.AsNoTracking().OrderBy(b => b.Name).Select(b => new MatrixAxisItemDto(b.Id, b.Name));

    public static IQueryable<MatrixAxisItemDto> CategoryAxis(AppDbContext db) =>
        db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new MatrixAxisItemDto(c.Id, c.Name));
}
