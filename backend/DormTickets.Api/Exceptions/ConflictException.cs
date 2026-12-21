namespace DormTickets.Api.Exceptions;

/// <summary>Operation violates a business rule or the current state of the resource (HTTP 409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
