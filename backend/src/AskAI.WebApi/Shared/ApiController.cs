using AskAI.Application.Shared.Models;
using AskAI.WebApi.Shared.Auth;
using Microsoft.AspNetCore.Mvc;

namespace AskAI.WebApi.Shared;

/// <summary>
/// Base for every controller: gives the authenticated user id and turns use case results into HTTP responses.
/// Errors become ProblemDetails with the Spanish message in "detail" and the error code in "code".
/// </summary>
[ApiController]
public abstract class ApiController : ControllerBase
{
    /// <summary>Id of the authenticated user. Available on every endpoint that requires authentication.</summary>
    protected Guid CurrentUserId
    {
        get { return User.GetUserId(); }
    }

    protected IActionResult FromResult<T>(Result<T> result)
    {
        if (!result.IsSuccess)
        {
            return ErrorResult(result.Error!);
        }

        return Ok(result.Value);
    }

    protected IActionResult FromResult(Result result)
    {
        if (!result.IsSuccess)
        {
            return ErrorResult(result.Error!);
        }

        return NoContent();
    }

    protected IActionResult ErrorResult(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Busy => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, detail: error.Message);
        problemDetails.Extensions["code"] = error.Code;

        return new ObjectResult(problemDetails) { StatusCode = statusCode };
    }
}
