using System.ComponentModel.DataAnnotations;
using CampSingle.Common.Utilities;

namespace CampSingle.API.Middlewares;

public class ExceptionHandlingMiddleware
{
    // save next execute middleware
    private readonly RequestDelegate next;

    // save error log
    private readonly ILogger<ExceptionHandlingMiddleware> logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    // each api request will call this method
    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            // continue to execute next middleware and controller
            await next(httpContext);
        }
        catch (Exception exception)
        {
            // log error and set status code 500
            logger.LogError(exception, "An unhandled exception occurred.");
            var statusCode = exception switch
            {
                UnauthorizedAccessException => StatusCodes.Status403Forbidden,
                KeyNotFoundException => StatusCodes.Status404NotFound,
                ValidationException => StatusCodes.Status400BadRequest,
                ArgumentException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };
            httpContext.Response.StatusCode = statusCode;
            
            // Keep production responses generic, but expose the diagnostic message in
            // the dedicated Testing environment so integration tests can identify
            // the failing application layer.
            var environment = httpContext.RequestServices
                .GetRequiredService<IHostEnvironment>();

            var message = environment.IsEnvironment("Testing")
                ? exception.Message
                : "An unexpected error occurred.";

            // create error response and return json
            var response = ApiResponse<object?>.FailureResponse(message, statusCode);
            await httpContext.Response.WriteAsJsonAsync(response);
        }
    }
}
