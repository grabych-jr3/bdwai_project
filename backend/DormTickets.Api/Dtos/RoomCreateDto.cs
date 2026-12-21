using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record RoomCreateDto(
    [Required(ErrorMessage = "Numer pokoju jest wymagany."),
     StringLength(10, MinimumLength = 1, ErrorMessage = "Numer pokoju musi mieć od 1 do 10 znaków.")] string Number,
    [Range(0, 30, ErrorMessage = "Piętro musi mieścić się w przedziale 0–30.")] int Floor);
