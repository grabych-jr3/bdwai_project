namespace DormTickets.Api.Services;

/// <summary>Abstraction over the stored procedures so services can be tested without SQL Server.</summary>
public interface ITicketProcedures
{
    Task AssignAsync(int ticketId, int? staffId, CancellationToken cancellationToken = default);

    Task ResolveAsync(int ticketId, int userId, CancellationToken cancellationToken = default);
}
