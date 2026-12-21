using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record BuildingCreateDto(
    [Required(ErrorMessage = "Nazwa budynku jest wymagana."),
     StringLength(100, MinimumLength = 2, ErrorMessage = "Nazwa budynku musi mieć od 2 do 100 znaków.")] string Name,
    [Required(ErrorMessage = "Adres jest wymagany."),
     StringLength(200, MinimumLength = 5, ErrorMessage = "Adres musi mieć od 5 do 200 znaków.")] string Address);
