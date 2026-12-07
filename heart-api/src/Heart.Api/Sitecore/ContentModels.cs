namespace Heart.Api.Sitecore;

public sealed record SiteSummary(string Name);

public sealed record SiteRoute(string RoutePath, string? ItemId, string? Name);
