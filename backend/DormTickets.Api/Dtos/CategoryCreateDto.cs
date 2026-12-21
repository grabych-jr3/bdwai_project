using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record CategoryCreateDto([Required, StringLength(50, MinimumLength = 2)] string Name);
