using System.Globalization;
using Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Presentation.Controllers;

[ApiControllerAttribute]
public abstract class ApiController : ControllerBase
{
    protected ObjectResult ErrorResponse(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.RateLimited => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        if (error.RetryAfter is { } retryAfter)
        {
            Response.Headers[HeaderNames.RetryAfter] =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return Problem(statusCode: status, detail: status < 500 ? error.Description : null);
    }
}
