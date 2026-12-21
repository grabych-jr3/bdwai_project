using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

public record CommentCreateDto(
    [Range(1, int.MaxValue)] int AuthorId,
    [Required, StringLength(1000, MinimumLength = 1)] string Content);
