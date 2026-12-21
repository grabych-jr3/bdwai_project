using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record LoginDto(
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(100)] string Password);
