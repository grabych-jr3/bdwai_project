using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

/// <summary>The author is the signed-in user.</summary>
public record CommentCreateDto(
    [Required(ErrorMessage = "Treść komentarza jest wymagana."),
     StringLength(1000, MinimumLength = 1, ErrorMessage = "Komentarz musi mieć od 1 do 1000 znaków.")] string Content);
