using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services;

public interface IReportService
{
    Task<ReportSummaryDto> GetSummaryAsync(CancellationToken ct = default);

    Task<List<TicketReportRowDto>> GetRowsAsync(
        int? buildingId, int? categoryId, DateTime? from, DateTime? to, CancellationToken ct = default);

    /// <summary>Per-month statistics of the given year (all 12 months are returned).</summary>
    Task<MonthlyReportDto> GetMonthlyAsync(int year, CancellationToken ct = default);

    /// <summary>Building x category matrix of ticket counts.</summary>
    Task<BuildingCategoryMatrixDto> GetBuildingCategoryMatrixAsync(CancellationToken ct = default);
}
