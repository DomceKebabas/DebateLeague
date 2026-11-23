using DebateLeague.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.API.Errors;

/// <summary>
/// The one place exceptions become HTTP responses (decision D10): domain exceptions map to
/// 400/403/404/409 and anything else is a 500 without internals. Bodies are RFC 7807
/// ProblemDetails, with the text also in a <c>message</c> field for the current frontend.
/// </summary>
public class ApiExceptionHandler : IExceptionHandler
{
    private readonly IHostEnvironment _environment;
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(
        IHostEnvironment environment,
        ILogger<ApiExceptionHandler> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            DomainException => (StatusCodes.Status400BadRequest, "Bad request"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        string? detail;
        if (exception is DomainException)
        {
            detail = exception.Message;
        }
        else if (exception is DbUpdateConcurrencyException)
        {
            // Someone else changed the same row first (optimistic concurrency): the client can retry.
            detail = "This was changed by someone else at the same moment. Please try again.";
        }
        else
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            // Internals (messages, stack traces) are only shown while developing.
            detail = _environment.IsDevelopment() ? exception.ToString() : null;
        }

        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        Decorate(problem, context);

        // Written directly (not through IProblemDetailsService), so the error body never depends
        // on the request's Accept header.
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", ct);
        return true;
    }

    /// <summary>Adds the `message` field (for the current frontend) and the trace id.</summary>
    public static void Decorate(ProblemDetails problem, HttpContext context)
    {
        problem.Extensions.TryAdd("message", problem.Detail ?? problem.Title);
        problem.Extensions.TryAdd("traceId", context.TraceIdentifier);
    }
}
