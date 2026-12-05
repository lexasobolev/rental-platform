using System.Security.Claims;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>Maps application results to HTTP responses (RFC 7807 problem details for errors).</summary>
internal static class ResultHttp
{
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : Problem(result.Error!);

    public static IResult ToHttp<T>(this Result<T> result) => result.ToHttp(TypedResults.Ok);

    public static IResult Problem(AppError error) => TypedResults.Problem(
        detail: error.Message,
        statusCode: error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        });

    /// <summary>Id of the signed-in user. Only call on endpoints that require authorization.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Endpoint requires an authenticated user."));
}
