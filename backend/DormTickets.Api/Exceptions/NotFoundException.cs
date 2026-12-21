namespace DormTickets.Api.Exceptions;

/// <summary>Requested resource does not exist (HTTP 404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
