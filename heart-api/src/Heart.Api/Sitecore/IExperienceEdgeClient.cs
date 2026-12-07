using System.Text.Json;

namespace Heart.Api.Sitecore;

public interface IExperienceEdgeClient
{
    /// <summary>Executes an arbitrary GraphQL query and deserializes the <c>data</c> node.</summary>
    Task<T?> QueryAsync<T>(string query, object? variables = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SiteSummary>> GetSitesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SiteRoute>> GetRoutesAsync(string site, string language, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, string>> GetDictionaryAsync(string site, string language, CancellationToken cancellationToken = default);

    /// <summary>Returns the rendered layout JSON for a route, or null if the route does not exist.</summary>
    Task<JsonElement?> GetLayoutAsync(string site, string routePath, string language, CancellationToken cancellationToken = default);

    /// <summary>Returns an item by path or ID, or null if it does not exist.</summary>
    Task<JsonElement?> GetItemAsync(string pathOrId, string language, CancellationToken cancellationToken = default);
}
