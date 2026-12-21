namespace DormTickets.Api.Exceptions;

/// <summary>The caller could not be authenticated (HTTP 401).</summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}
