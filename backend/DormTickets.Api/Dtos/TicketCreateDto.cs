using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

/// <summary>Only residents create tickets; the reporter is the signed-in user and the room comes from their profile.</summary>
public record TicketCreateDto(
    [Required(ErrorMessage = "Tytuł jest wymagany."),
     StringLength(150, MinimumLength = 5, ErrorMessage = "Tytuł musi mieć od 5 do 150 znaków.")] string Title,
    [Required(ErrorMessage = "Opis jest wymagany."),
     StringLength(2000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od 10 do 2000 znaków.")] string Description,
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz poprawną kategorię.")] int CategoryId,
    [EnumDataType(typeof(TicketPriority), ErrorMessage = "Niepoprawny priorytet.")] TicketPriority Priority);
