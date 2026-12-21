using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services;

public interface IReportService
{
    Task<ReportSummaryDto> GetSummaryAsync(CancellationToken ct = default);

    Task<List<TicketReportRowDto>> GetRowsAsync(
        int? buildingId, int? categoryId, DateTime? from, DateTime? to, CancellationToken ct = default);
}
