namespace DormTickets.Api.Dtos;

public record StatusCountDto(string Status, int Count);

public record BuildingReportDto(string BuildingName, int Total, int Open, int Closed);

public record CategoryReportDto(string CategoryName, int Total, decimal? AvgResolutionHours);

public record StaffReportDto(string AssigneeName, int ActiveCount, int DoneCount);

public record ReportSummaryDto(
    int TotalTickets,
    List<StatusCountDto> ByStatus,
    List<BuildingReportDto> ByBuilding,
    List<CategoryReportDto> ByCategory,
    List<StaffReportDto> ByStaff);

public record TicketReportRowDto(
    int TicketId,
    string Title,
    string Status,
    string Priority,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    int BuildingId,
    string BuildingName,
    string RoomNumber,
    int CategoryId,
    string CategoryName,
    string ReporterName,
    int? AssigneeId,
    string? AssigneeName,
    decimal? ResolutionHours);

/// <summary>One calendar month of the monthly report (tickets are counted by creation month, resolved ones by resolution month).</summary>
public record MonthlyReportRowDto(
    int Month,
    int TicketsCreated,
    int TicketsResolved,
    decimal? AvgResolutionHours,
    decimal UrgentPercent);

public record MonthlyReportDto(int Year, List<MonthlyReportRowDto> Months);

public record MatrixAxisItemDto(int Id, string Name);

public record MatrixCellDto(int BuildingId, int CategoryId, int Count);

public record BuildingCategoryMatrixDto(
    List<MatrixAxisItemDto> Buildings,
    List<MatrixAxisItemDto> Categories,
    List<MatrixCellDto> Cells);
