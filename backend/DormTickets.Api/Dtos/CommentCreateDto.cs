using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

/// <summary>The author is the signed-in user.</summary>
public record CommentCreateDto([Required, StringLength(1000, MinimumLength = 1)] string Content);
