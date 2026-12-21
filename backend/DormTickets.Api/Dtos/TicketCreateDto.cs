using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

/// <summary>
/// The room is always taken from the reporter. A resident reports as themselves (ReporterId is ignored);
/// an administrator must give the id of the resident on whose behalf the ticket is created.
/// </summary>
public record TicketCreateDto(
    [Required(ErrorMessage = "Tytuł jest wymagany."),
     StringLength(150, MinimumLength = 5, ErrorMessage = "Tytuł musi mieć od 5 do 150 znaków.")] string Title,
    [Required(ErrorMessage = "Opis jest wymagany."),
     StringLength(2000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od 10 do 2000 znaków.")] string Description,
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz poprawną kategorię.")] int CategoryId,
    [EnumDataType(typeof(TicketPriority), ErrorMessage = "Niepoprawny priorytet.")] TicketPriority Priority,
    [Range(1, int.MaxValue, ErrorMessage = "Niepoprawny identyfikator mieszkańca.")] int? ReporterId = null);
