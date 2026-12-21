using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Services;

public interface ITicketService
{
    Task<List<TicketListItemDto>> GetAllAsync(TicketFilter filter, CancellationToken ct = default);
    Task<TicketDetailsDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TicketDetailsDto> CreateAsync(TicketCreateDto dto, CancellationToken ct = default);
    Task<TicketDetailsDto> UpdateAsync(int id, TicketUpdateDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<TicketDetailsDto> ChangeStatusAsync(int id, TicketStatus newStatus, CancellationToken ct = default);
    Task<TicketDetailsDto> AssignAsync(int id, int? staffId, CancellationToken ct = default);
    /// <summary>Staff takes a New, unassigned ticket for themselves.</summary>
    Task<TicketDetailsDto> TakeAsync(int id, CancellationToken ct = default);
    Task<TicketDetailsDto> CloseAsync(int id, CancellationToken ct = default);
    Task<List<CommentDto>> GetCommentsAsync(int ticketId, CancellationToken ct = default);
    Task<CommentDto> AddCommentAsync(int ticketId, CommentCreateDto dto, CancellationToken ct = default);
}
