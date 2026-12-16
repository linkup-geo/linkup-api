using Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Web.Infrastructure;

public sealed class GlobalExceptionHandler(IHostEnvironment environment, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var result = exception switch
        {
            ValidationException validation => Results.ValidationProblem(validation.Errors),
            // A missing parameter or a body that can't be read.
            BadHttpRequestException bad => Results.Problem(statusCode: bad.StatusCode, title: "The request is invalid."),
            _ => Unexpected(context, exception)
        };

        await result.ExecuteAsync(context);
        return true;
    }

    private IResult Unexpected(HttpContext context, Exception exception)
    {
        logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);

        return Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "An unexpected error occurred.",
            // Exception messages can carry internals, so only developers see them.
            detail: environment.IsDevelopment() ? exception.Message : null);
    }
}
