using Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace Web.Infrastructure;

/// <summary>The only place where an <see cref="ErrorType"/> becomes an HTTP status code.</summary>
public static class ResultExtensions
{
    public static IResult ToHttpResult(this Result result, int successStatus = StatusCodes.Status204NoContent) =>
        result.Error is { } error ? Problem(error) : Results.StatusCode(successStatus);

    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.Error is { } error ? Problem(error) : Results.Ok(result.Value);

    private static IResult Problem(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(new ProblemDetails
        {
            Title = error.Message,
            Status = status,
            Extensions = { ["code"] = error.Code }
        });
    }
}
