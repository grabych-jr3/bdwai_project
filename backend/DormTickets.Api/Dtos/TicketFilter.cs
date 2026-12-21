using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public class TicketFilter
{
    public TicketStatus? Status { get; init; }
    public TicketPriority? Priority { get; init; }
    public int? BuildingId { get; init; }
    public int? CategoryId { get; init; }
    public int? AssigneeId { get; init; }
    public int? ReporterId { get; init; }

    /// <summary>Staff only: Mine (default) = assigned to the caller, Available = New and not assigned yet. Ignored for other roles.</summary>
    public TicketScope? Scope { get; init; }

    /// <summary>Text matched against the ticket title and description.</summary>
    public string? Search { get; init; }
}
