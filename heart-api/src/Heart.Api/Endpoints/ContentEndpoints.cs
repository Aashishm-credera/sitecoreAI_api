using System.Text.Json;
using Heart.Api.Sitecore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Heart.Api.Endpoints;

public static class ContentEndpoints
{
    public const string CachePolicy = "SitecoreContent";

    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api")
            .WithTags("Content")
            .CacheOutput(CachePolicy);

        api.MapGet("/sites", GetSites)
            .WithName(nameof(GetSites))
            .WithSummary("Lists the sites published to Experience Edge.");

        api.MapGet("/sites/{site}/routes", GetRoutes)
            .WithName(nameof(GetRoutes))
            .WithSummary("Lists every route (page) of a site.");

        api.MapGet("/sites/{site}/dictionary", GetDictionary)
            .WithName(nameof(GetDictionary))
            .WithSummary("Returns the dictionary phrases of a site as key/value pairs.");

        api.MapGet("/layout", GetLayout)
            .WithName(nameof(GetLayout))
            .WithSummary("Returns the rendered layout JSON for a route.");

        api.MapGet("/items", GetItem)
            .WithName(nameof(GetItem))
            .WithSummary("Returns an item and its fields by path or ID.");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<SiteSummary>>> GetSites(
        IExperienceEdgeClient edge, CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await edge.GetSitesAsync(cancellationToken));
    }

    private static async Task<Ok<IReadOnlyList<SiteRoute>>> GetRoutes(
        string site, string? language,
        IExperienceEdgeClient edge, IOptions<SitecoreOptions> options, CancellationToken cancellationToken)
    {
        var routes = await edge.GetRoutesAsync(site, language ?? options.Value.DefaultLanguage, cancellationToken);
        return TypedResults.Ok(routes);
    }

    private static async Task<Ok<IReadOnlyDictionary<string, string>>> GetDictionary(
        string site, string? language,
        IExperienceEdgeClient edge, IOptions<SitecoreOptions> options, CancellationToken cancellationToken)
    {
        var dictionary = await edge.GetDictionaryAsync(site, language ?? options.Value.DefaultLanguage, cancellationToken);
        return TypedResults.Ok(dictionary);
    }

    private static async Task<Results<Ok<JsonElement>, ProblemHttpResult, ValidationProblem>> GetLayout(
        string? path, string? site, string? language,
        IExperienceEdgeClient edge, IOptions<SitecoreOptions> options, CancellationToken cancellationToken)
    {
        site ??= options.Value.DefaultSite;
        if (string.IsNullOrWhiteSpace(site))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["site"] = [$"A site is required when {SitecoreOptions.SectionName}:DefaultSite is not configured."],
            });
        }

        var routePath = string.IsNullOrWhiteSpace(path) ? "/" : path;
        language ??= options.Value.DefaultLanguage;
        var layout = await edge.GetLayoutAsync(site, routePath, language, cancellationToken);

        return layout is { } rendered
            ? TypedResults.Ok(rendered)
            : NotFound($"No route '{routePath}' found for site '{site}' in language '{language}'.");
    }

    private static async Task<Results<Ok<JsonElement>, ProblemHttpResult>> GetItem(
        string path, string? language,
        IExperienceEdgeClient edge, IOptions<SitecoreOptions> options, CancellationToken cancellationToken)
    {
        language ??= options.Value.DefaultLanguage;
        var item = await edge.GetItemAsync(path, language, cancellationToken);

        return item is { } found
            ? TypedResults.Ok(found)
            : NotFound($"No item '{path}' found in language '{language}'.");
    }

    private static ProblemHttpResult NotFound(string detail) =>
        TypedResults.Problem(detail, statusCode: StatusCodes.Status404NotFound);
}
