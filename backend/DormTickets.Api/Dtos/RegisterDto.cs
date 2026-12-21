using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record RegisterDto(
    [Required(ErrorMessage = "Imię jest wymagane."),
     StringLength(50, MinimumLength = 2, ErrorMessage = "Imię musi mieć od 2 do 50 znaków.")] string FirstName,
    [Required(ErrorMessage = "Nazwisko jest wymagane."),
     StringLength(50, MinimumLength = 2, ErrorMessage = "Nazwisko musi mieć od 2 do 50 znaków.")] string LastName,
    [Required(ErrorMessage = "Adres e-mail jest wymagany."),
     EmailAddress(ErrorMessage = "Niepoprawny format adresu e-mail."),
     StringLength(100, ErrorMessage = "Adres e-mail może mieć maksymalnie 100 znaków.")] string Email,
    [Required(ErrorMessage = "Hasło jest wymagane."),
     StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć od 8 do 100 znaków.")] string Password,
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz pokój.")] int RoomId);

public record RegisterResponseDto(string Message);
