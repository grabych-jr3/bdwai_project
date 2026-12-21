using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record TicketUpdateDto(
    [Required, StringLength(150, MinimumLength = 5)] string Title,
    [Required, StringLength(2000, MinimumLength = 10)] string Description,
    [Range(1, int.MaxValue)] int CategoryId,
    TicketPriority Priority);
