using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace DormTickets.Api.Middleware;

/// <summary>Polish model-binding messages and the 400 response for invalid models.</summary>
public static class ApiValidation
{
    public static void ConfigureMessages(DefaultModelBindingMessageProvider messages)
    {
        messages.SetMissingBindRequiredValueAccessor(field => $"Brakuje wartości pola {field}.");
        messages.SetMissingKeyOrValueAccessor(() => "Wymagana jest wartość.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "Treść żądania jest wymagana.");
        messages.SetValueMustNotBeNullAccessor(field => $"Pole {field} jest wymagane.");
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Wartość „{value}” jest niepoprawna dla pola {field}.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Wartość „{value}” jest niepoprawna.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"Podana wartość jest niepoprawna dla pola {field}.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Podana wartość jest niepoprawna.");
        messages.SetValueIsInvalidAccessor(value => $"Wartość „{value}” jest niepoprawna.");
        messages.SetValueMustBeANumberAccessor(field => $"Pole {field} musi być liczbą.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Wartość musi być liczbą.");
    }

    public static IActionResult CreateResponse(ActionContext context)
    {
        var errors = new Dictionary<string, string[]>();
        var hasBodyFormatError = context.ModelState.Keys.Any(k => k.Length == 0 || k.StartsWith('$'));
        var parameterNames = context.ActionDescriptor.Parameters.Select(p => p.Name).ToHashSet();

        foreach (var (key, entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0)
                continue;
            // A malformed or empty body also yields an English "<parameter> field is required" error; the format error says it all.
            if (hasBodyFormatError && parameterNames.Contains(key))
                continue;

            // Keys starting with "$" come from the JSON parser (e.g. "$" or "$.priority"); its messages are in English.
            var isJsonError = key.StartsWith('$');
            var field = isJsonError ? key.TrimStart('$').TrimStart('.') : key;
            var messages = entry.Errors
                .Select(e => !isJsonError && e.Exception is null
                    ? e.ErrorMessage
                    : string.IsNullOrEmpty(field)
                        ? "Treść żądania ma niepoprawny format (np. błędny JSON)."
                        : $"Pole {field} ma niepoprawną wartość lub format.")
                .Distinct()
                .ToArray();
            errors[string.IsNullOrEmpty(field) ? "request" : field] = messages;
        }

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Niepoprawne dane",
            Detail = "Popraw zaznaczone pola i spróbuj ponownie.",
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" }
        };
    }
}
