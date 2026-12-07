using System.ComponentModel.DataAnnotations;

namespace Heart.Api.Sitecore;

/// <summary>
/// Connection settings for SitecoreAI Experience Edge (bound from the "SitecoreAI" config section).
/// </summary>
public sealed class SitecoreOptions
{
    public const string SectionName = "SitecoreAI";

    /// <summary>
    /// GraphQL endpoint. Defaults to the Experience Edge delivery endpoint; point it at
    /// https://{cm-host}/sitecore/api/graph/edge for preview against a CM instance.
    /// </summary>
    [Required, Url]
    public string EdgeEndpoint { get; set; } = "https://edge-platform.sitecorecloud.io/v1/content/api/graphql/v1";

    /// <summary>Sitecore Context ID (sent as the sitecoreContextId query parameter).</summary>
    public string? ContextId { get; set; }

    /// <summary>Delivery / preview API key (sent as the sc_apikey header). Used when no ContextId is set.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Site name used when a request does not specify one.</summary>
    public string? DefaultSite { get; set; }

    [Required]
    public string DefaultLanguage { get; set; } = "en";

    /// <summary>Output cache duration for content endpoints. 0 disables caching.</summary>
    [Range(0, 86400)]
    public int CacheSeconds { get; set; } = 60;

    public Uri GetEndpointUri()
    {
        if (string.IsNullOrWhiteSpace(ContextId))
        {
            return new Uri(EdgeEndpoint);
        }

        var separator = EdgeEndpoint.Contains('?') ? '&' : '?';
        return new Uri($"{EdgeEndpoint}{separator}sitecoreContextId={Uri.EscapeDataString(ContextId)}");
    }
}
