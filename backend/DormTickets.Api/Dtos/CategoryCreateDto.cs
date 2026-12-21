using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record CategoryCreateDto(
    [Required(ErrorMessage = "Nazwa kategorii jest wymagana."),
     StringLength(50, MinimumLength = 2, ErrorMessage = "Nazwa kategorii musi mieć od 2 do 50 znaków.")] string Name);
