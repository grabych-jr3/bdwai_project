using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record BuildingCreateDto(
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [Required, StringLength(200, MinimumLength = 5)] string Address);
