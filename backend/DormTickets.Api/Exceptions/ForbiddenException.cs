namespace DormTickets.Api.Exceptions;

/// <summary>The authenticated user is not allowed to perform the operation (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
