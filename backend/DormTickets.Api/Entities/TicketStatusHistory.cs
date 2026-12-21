namespace DormTickets.Api.Entities;

public class TicketStatusHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }

    public Ticket Ticket { get; set; } = null!;
}
