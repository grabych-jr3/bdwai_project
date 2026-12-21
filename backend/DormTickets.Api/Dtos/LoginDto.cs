using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record LoginDto(
    [Required(ErrorMessage = "Podaj adres e-mail."),
     EmailAddress(ErrorMessage = "Niepoprawny format adresu e-mail."),
     StringLength(100, ErrorMessage = "Adres e-mail może mieć maksymalnie 100 znaków.")] string Email,
    [Required(ErrorMessage = "Podaj hasło."),
     StringLength(100, ErrorMessage = "Hasło może mieć maksymalnie 100 znaków.")] string Password);
