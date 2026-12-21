namespace DormTickets.Api.Exceptions;

/// <summary>Request is semantically invalid (HTTP 400).</summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message)
    {
    }
}
