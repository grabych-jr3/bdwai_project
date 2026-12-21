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
}
