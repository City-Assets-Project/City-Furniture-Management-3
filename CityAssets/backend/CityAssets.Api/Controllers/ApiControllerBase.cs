using CityAssets.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>Base class for our controllers: turns a failed ServiceResult into a ProblemDetails response.</summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult ServiceProblem<T>(ServiceResult<T> result)
    {
        var (status, title) = result.Error switch
        {
            ServiceError.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ServiceError.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status400BadRequest, "Invalid request"),
        };
        return Problem(statusCode: status, title: title, detail: result.Message);
    }
}
