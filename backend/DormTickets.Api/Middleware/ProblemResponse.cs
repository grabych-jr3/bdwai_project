using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Middleware;

/// <summary>Writes RFC 7807 problem details responses (used for 401 and 403 produced outside controllers).</summary>
public static class ProblemResponse
{
    public static Task WriteAsync(HttpContext context, int status, string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", context.RequestAborted);
    }
}
