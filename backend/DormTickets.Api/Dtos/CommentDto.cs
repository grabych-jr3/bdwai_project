using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record CommentDto(
    int Id,
    int AuthorId,
    string AuthorName,
    UserRole AuthorRole,
    string Content,
    DateTime CreatedAt);
