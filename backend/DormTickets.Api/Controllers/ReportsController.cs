using Microsoft.AspNetCore.Authorization;
using DormTickets.Api.Dtos;
using DormTickets.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Summary: tickets by status, building, category (with average resolution time) and staff.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ReportSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportSummaryDto>> GetSummary(CancellationToken ct) =>
        Ok(await _reports.GetSummaryAsync(ct));

    /// <summary>Rows of the vw_TicketReport view with optional filters.</summary>
    [HttpGet("tickets")]
    [ProducesResponseType(typeof(List<TicketReportRowDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TicketReportRowDto>>> GetTickets(
        [FromQuery] int? buildingId,
        [FromQuery] int? categoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct) =>
        Ok(await _reports.GetRowsAsync(buildingId, categoryId, from, to, ct));

    /// <summary>
    /// Monthly statistics of a year: tickets created (and the share of urgent ones, in %), tickets resolved
    /// and their average resolution time in hours. All 12 months are returned; months without data contain zeros.
    /// </summary>
    [HttpGet("monthly")]
    [ProducesResponseType(typeof(MonthlyReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MonthlyReportDto>> GetMonthly([FromQuery] int? year, CancellationToken ct) =>
        Ok(await _reports.GetMonthlyAsync(year ?? DateTime.UtcNow.Year, ct));

    /// <summary>Number of tickets per building and category (only non-empty cells are listed).</summary>
    [HttpGet("matrix")]
    [ProducesResponseType(typeof(BuildingCategoryMatrixDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BuildingCategoryMatrixDto>> GetMatrix(CancellationToken ct) =>
        Ok(await _reports.GetBuildingCategoryMatrixAsync(ct));
}
