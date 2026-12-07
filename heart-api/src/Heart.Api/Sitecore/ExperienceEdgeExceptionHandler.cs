using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Heart.Api.Sitecore;

/// <summary>
/// Maps <see cref="ExperienceEdgeException"/> to 502, and invalid <see cref="SitecoreOptions"/> to 503,
/// as ProblemDetails responses.
/// </summary>
internal sealed class ExperienceEdgeExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<ExperienceEdgeExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ExperienceEdgeException => (StatusCodes.Status502BadGateway, "Sitecore Experience Edge request failed"),
            OptionsValidationException { OptionsType: var type } when type == typeof(SitecoreOptions)
                => (StatusCodes.Status503ServiceUnavailable, "Sitecore connection is not configured"),
            _ => (0, null),
        };

        if (title is null)
        {
            return false;
        }

        logger.LogError(exception, "{Title}", title);

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = environment.IsDevelopment() ? exception.Message : null,
            },
        });
    }
}
