using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

/// <summary>
/// The room is always taken from the reporter. A resident reports as themselves (ReporterId is ignored);
/// an administrator must give the id of the resident on whose behalf the ticket is created.
/// </summary>
public record TicketCreateDto(
    [Required, StringLength(150, MinimumLength = 5)] string Title,
    [Required, StringLength(2000, MinimumLength = 10)] string Description,
    [Range(1, int.MaxValue)] int CategoryId,
    TicketPriority Priority,
    [Range(1, int.MaxValue)] int? ReporterId = null);
