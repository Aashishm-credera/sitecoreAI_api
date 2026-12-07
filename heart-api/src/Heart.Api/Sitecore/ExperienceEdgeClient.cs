using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Heart.Api.Sitecore;

public sealed class ExperienceEdgeClient(
    HttpClient httpClient,
    IOptions<SitecoreOptions> options,
    ILogger<ExperienceEdgeClient> logger) : IExperienceEdgeClient
{
    private const int PageSize = 100;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Uri _endpoint = options.Value.GetEndpointUri();

    public async Task<T?> QueryAsync<T>(string query, object? variables = null, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            _endpoint, new GraphQLRequest(query, variables), JsonOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Experience Edge returned {StatusCode}: {Body}", (int)response.StatusCode, body);
            throw new ExperienceEdgeException($"Experience Edge returned HTTP {(int)response.StatusCode}.");
        }

        var result = await response.Content.ReadFromJsonAsync<GraphQLResponse<T>>(JsonOptions, cancellationToken);

        if (result?.Errors is { Count: > 0 } errors)
        {
            var message = string.Join("; ", errors.Select(e => e.Message));
            logger.LogWarning("Experience Edge GraphQL errors: {Errors}", message);
            throw new ExperienceEdgeException($"Experience Edge GraphQL error: {message}");
        }

        return result is null ? default : result.Data;
    }

    public async Task<IReadOnlyList<SiteSummary>> GetSitesAsync(CancellationToken cancellationToken = default)
    {
        var data = await QueryAsync<SitesData>(Queries.Sites, cancellationToken: cancellationToken);
        return data?.Site?.SiteInfoCollection ?? [];
    }

    public async Task<IReadOnlyList<SiteRoute>> GetRoutesAsync(string site, string language, CancellationToken cancellationToken = default)
    {
        var routes = new List<SiteRoute>();

        await foreach (var result in ReadAllPagesAsync<RouteResult>(
            Queries.Routes, site, language, info => info.Routes, cancellationToken))
        {
            routes.Add(new SiteRoute(result.RoutePath, result.Route?.Id, result.Route?.Name));
        }

        return routes;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetDictionaryAsync(string site, string language, CancellationToken cancellationToken = default)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);

        await foreach (var entry in ReadAllPagesAsync<DictionaryEntry>(
            Queries.Dictionary, site, language, info => info.Dictionary, cancellationToken))
        {
            dictionary[entry.Key] = entry.Value;
        }

        return dictionary;
    }

    public async Task<JsonElement?> GetLayoutAsync(string site, string routePath, string language, CancellationToken cancellationToken = default)
    {
        var data = await QueryAsync<LayoutData>(
            Queries.Layout, new { site, routePath, language }, cancellationToken);

        return data?.Layout?.Item?.Rendered;
    }

    public async Task<JsonElement?> GetItemAsync(string pathOrId, string language, CancellationToken cancellationToken = default)
    {
        var data = await QueryAsync<ItemData>(
            Queries.Item, new { path = pathOrId, language }, cancellationToken);

        return data?.Item is { ValueKind: JsonValueKind.Object } item ? item : null;
    }

    /// <summary>Follows Experience Edge cursor pagination for a siteInfo connection.</summary>
    private async IAsyncEnumerable<TResult> ReadAllPagesAsync<TResult>(
        string query,
        string site,
        string language,
        Func<SiteInfo<TResult>, Page<TResult>?> selectPage,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? after = null;

        do
        {
            var data = await QueryAsync<SiteInfoData<TResult>>(
                query, new { site, language, first = PageSize, after }, cancellationToken);

            var info = data?.Site?.SiteInfo;
            var page = info is null ? null : selectPage(info);
            if (page is null)
            {
                yield break;
            }

            foreach (var result in page.Results)
            {
                yield return result;
            }

            after = page.PageInfo.HasNext ? page.PageInfo.EndCursor : null;
        }
        while (after is not null);
    }

    private sealed record SitesData(SitesNode? Site);
    private sealed record SitesNode(IReadOnlyList<SiteSummary>? SiteInfoCollection);

    private sealed record SiteInfoData<TResult>(SiteInfoNode<TResult>? Site);
    private sealed record SiteInfoNode<TResult>(SiteInfo<TResult>? SiteInfo);
    private sealed record SiteInfo<TResult>(Page<TResult>? Routes, Page<TResult>? Dictionary);

    private sealed record RouteResult(string RoutePath, RouteItem? Route);
    private sealed record RouteItem(string? Id, string? Name);
    private sealed record DictionaryEntry(string Key, string Value);

    private sealed record LayoutData(LayoutNode? Layout);
    private sealed record LayoutNode(LayoutItem? Item);
    private sealed record LayoutItem(JsonElement? Rendered);

    private sealed record ItemData(JsonElement? Item);
}
