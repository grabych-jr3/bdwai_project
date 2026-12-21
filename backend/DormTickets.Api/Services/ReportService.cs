using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ReportSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var byStatus = await ReportQueries.ByStatus(_db.TicketReport).ToListAsync(ct);
        var byBuilding = await ReportQueries.ByBuilding(_db.TicketReport).ToListAsync(ct);
        var byCategory = await ReportQueries.ByCategory(_db).ToListAsync(ct);
        var byStaff = await ReportQueries.ByStaff(_db.TicketReport).ToListAsync(ct);

        return new ReportSummaryDto(byStatus.Sum(s => s.Count), byStatus, byBuilding, byCategory, byStaff);
    }

    public Task<List<TicketReportRowDto>> GetRowsAsync(
        int? buildingId, int? categoryId, DateTime? from, DateTime? to, CancellationToken ct = default) =>
        ReportQueries.Rows(_db.TicketReport, buildingId, categoryId, from, to).ToListAsync(ct);

    public async Task<MonthlyReportDto> GetMonthlyAsync(int year, CancellationToken ct = default)
    {
        if (year is < 2000 or > 2100)
            throw new BadRequestException("Rok musi mieścić się w przedziale 2000–2100.");

        var created = await ReportAggregations.CreatedByMonth(_db.TicketReport, year).ToListAsync(ct);
        var resolved = await ReportAggregations.ResolvedByMonth(_db.TicketReport, year).ToListAsync(ct);

        return new MonthlyReportDto(year, ReportAggregations.CombineMonthly(created, resolved));
    }

    public async Task<BuildingCategoryMatrixDto> GetBuildingCategoryMatrixAsync(CancellationToken ct = default)
    {
        var buildings = await ReportQueries.BuildingAxis(_db).ToListAsync(ct);
        var categories = await ReportQueries.CategoryAxis(_db).ToListAsync(ct);
        var cells = (await ReportAggregations.BuildingCategoryCells(_db.TicketReport).ToListAsync(ct))
            .OrderBy(c => c.BuildingId).ThenBy(c => c.CategoryId)
            .ToList();

        return new BuildingCategoryMatrixDto(buildings, categories, cells);
    }
}
