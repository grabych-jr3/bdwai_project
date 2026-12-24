using DormTickets.Api.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace DormTickets.Api.Middleware;

/// <summary>Maps application and database exceptions to RFC 7807 problem details.</summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = Map(exception);
        var userId = httpContext.User.FindFirst("sub")?.Value ?? "anonymous";

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path} (user {UserId})",
                httpContext.Request.Method, httpContext.Request.Path, userId);
        }
        else
        {
            _logger.LogWarning("Request {Method} {Path} by user {UserId} rejected with {Status}: {Message}",
                httpContext.Request.Method, httpContext.Request.Path, userId, status, exception.Message);
        }

        await ProblemResponse.WriteAsync(httpContext, status, title, detail);
        return true;
    }

    private static (int Status, string Title, string Detail) Map(Exception exception) => exception switch
    {
        NotFoundException e => (StatusCodes.Status404NotFound, "Nie znaleziono zasobu", e.Message),
        ConflictException e => (StatusCodes.Status409Conflict, "Konflikt", e.Message),
        BadRequestException e => (StatusCodes.Status400BadRequest, "Niepoprawne żądanie", e.Message),
        UnauthorizedException e => (StatusCodes.Status401Unauthorized, "Brak uwierzytelnienia", e.Message),
        ForbiddenException e => (StatusCodes.Status403Forbidden, "Brak dostępu", e.Message),
        // Errors raised by the stored procedures (THROW 50001-50006); the SQL text is English, so map to Polish here.
        SqlException e when e.Number == 50001 => (StatusCodes.Status404NotFound, "Nie znaleziono zasobu", "Nie znaleziono zgłoszenia."),
        SqlException e when e.Number == 50002 => (StatusCodes.Status409Conflict, "Konflikt", "Zgłoszenie można przypisać tylko w stanie Nowe lub Przypisane."),
        SqlException e when e.Number == 50003 => (StatusCodes.Status400BadRequest, "Niepoprawne żądanie", "Wskazany użytkownik nie jest pracownikiem obsługi."),
        SqlException e when e.Number == 50004 => (StatusCodes.Status409Conflict, "Konflikt", "Brak dostępnych pracowników do przypisania zgłoszenia."),
        SqlException e when e.Number == 50005 => (StatusCodes.Status409Conflict, "Konflikt", "Zgłoszenie można oznaczyć jako rozwiązane tylko w stanie W realizacji."),
        SqlException e when e.Number == 50006 => (StatusCodes.Status403Forbidden, "Brak dostępu", "Zgłoszenie może rozwiązać tylko przypisany pracownik lub administrator."),
        _ => (StatusCodes.Status500InternalServerError, "Błąd serwera", "Wystąpił nieoczekiwany błąd.")
    };
}
