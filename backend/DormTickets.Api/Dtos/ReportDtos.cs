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
