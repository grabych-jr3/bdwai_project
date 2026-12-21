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

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning("Request {Method} {Path} rejected with {Status}: {Message}",
                httpContext.Request.Method, httpContext.Request.Path, status, exception.Message);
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
        SqlException e when e.Number == 50001 => (StatusCodes.Status404NotFound, "Nie znaleziono zasobu", e.Message),
        SqlException e when e.Number is 50002 or 50004 or 50005 => (StatusCodes.Status409Conflict, "Konflikt", e.Message),
        SqlException e when e.Number == 50003 => (StatusCodes.Status400BadRequest, "Niepoprawne żądanie", e.Message),
        _ => (StatusCodes.Status500InternalServerError, "Błąd serwera", "Wystąpił nieoczekiwany błąd.")
    };
}
