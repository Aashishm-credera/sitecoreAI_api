# Heart API

ASP.NET Core (.NET 10) Web API that serves SitecoreAI content from **Experience Edge** over GraphQL.
It works as a backend for frontend (BFF): the frontend calls this API, and the Edge credentials stay on the server.

## Project layout

```
HeartApi.sln
src/Heart.Api/
  Program.cs                      # hosting, OpenAPI, CORS, output cache, health checks
  Endpoints/ContentEndpoints.cs   # minimal API endpoints under /api
  Sitecore/                       # Experience Edge client, options, GraphQL queries, health check, error handling
```

NuGet package versions are set directly on each `<PackageReference>` in the project's `.csproj`.
[nuget.config](nuget.config) restores `Arc.*` packages from the
Dataweavers public feed and everything else from nuget.org.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A SitecoreAI environment with either a **Context ID** or an **Edge delivery / preview API key**

## SitecoreAI environment

| | |
| --- | --- |
| Site | `Heart` (default language `en`) |
| Content root | `/sitecore/content/AHA/Heart` (home: `/sitecore/content/AHA/Heart/Home`) |
| Environment ID | `7muqLcl9M9ougnbQ32dUrU` (nonprod, region `aue`) |
| Environment host | `xmc-dataweavers8c4b-arcdemo60cf-dwdev02f8.sitecorecloud.io` |
| Dashboard | https://xmc-dataweavers8c4b-arcdemo60cf-dwdev02f8.sitecorecloud.io/sitecore |
| XM Cloud repository | `mehedidataweavers/dwxmcloud` (auto-deploys on commit) |

The environment has two Edge Context IDs. You can get both from the Deploy portal or from the rendering host's `.env`.

- **Preview.** Serves unpublished content. Use it for local development. It is the same value as `SITECORE_EDGE_CONTEXT_ID` in the Next.js app.
- **Live.** Serves published content only. Use it in deployed environments. At the time of writing, Heart had not been published to Edge yet, so the live ID returns no site.

Context IDs and API keys are never committed. Set them in user secrets or environment variables (see below).

## Configuration

Settings live in the `SitecoreAI` section:

| Key | Description |
| --- | --- |
| `EdgeEndpoint` | GraphQL endpoint. Default: `https://edge-platform.sitecorecloud.io/v1/content/api/graphql/v1`. For preview against a CM, use `https://<cm-host>/sitecore/api/graph/edge`. |
| `ContextId` | Sitecore Context ID. Sent as the `sitecoreContextId` query parameter. |
| `ApiKey` | Delivery / preview API key. Sent as the `sc_apikey` header. |
| `DefaultSite` | Site used when a request does not pass `site`. Default: `Heart`. |
| `DefaultLanguage` | Default language. Default: `en`. |
| `CacheSeconds` | Output-cache duration for content endpoints. `0` turns caching off (the Development setting). |

Either `ContextId` or `ApiKey` is required. If both are missing, the app still starts, but `/healthz/ready` reports
unhealthy and the content endpoints return `503`.

`Cors:AllowedOrigins` lists the frontend origins that may call the API.

Keep secrets out of `appsettings.json`. For local development, put the **preview** Context ID in user secrets:

```bash
cd src/Heart.Api
dotnet user-secrets set "SitecoreAI:ContextId" "<preview-context-id>"
```

In Visual Studio, you can instead right-click **Heart.Api** and choose **Manage User Secrets**.

In deployed environments, set the **live** Context ID as the environment variable `SitecoreAI__ContextId`, or use Key Vault.

## Build and run

```bash
dotnet build
dotnet run --project src/Heart.Api
```

In Development, the OpenAPI document is served at `http://localhost:5080/openapi/v1.json`.
[src/Heart.Api/Heart.Api.http](src/Heart.Api/Heart.Api.http) has sample requests.

## Health checks

The health endpoints follow the Dataweavers Arc convention and use the `Arc.HealthChecks` package. Dataweavers
monitoring and Arc use them for health visibility and as resource health checks, so keep the paths stable.

| Endpoint | Point at it from | Checks | Response |
| --- | --- | --- | --- |
| `GET /healthz/live` | Front Door or uptime probes | None. The process is up. | `200 Healthy` |
| `GET /healthz/ready` | App Service "Health check" or a readiness probe | Sitecore settings and an Experience Edge query (5-second timeout) | `200 Healthy` or `503 Unhealthy` |
| `GET /healthz/validate` | People investigating an incident | Same as ready | JSON with the status of each check |

Settings are validated lazily, with no `ValidateOnStart()`. A missing Context ID therefore shows up as an unhealthy
readiness result instead of a container that fails to start. Health check responses and logs never include the
Context ID or the API key.

To add a check, tag it `HealthCheckTags.Config` if it only validates bound settings (use `AddOptionsHealthCheck<T>`).
Tag it `HealthCheckTags.Dependency` if it performs I/O. See `Sitecore/ExperienceEdgeHealthCheck.cs` for an example.

## Application Insights

Telemetry is enabled only when a connection string is set, through `ApplicationInsights:ConnectionString` or the
`APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable. Local runs without one send nothing.

`ILogger<T>` calls anywhere in the app flow to Application Insights and are correlated with the request telemetry.
`appsettings.json` raises the Application Insights log level from the SDK default (`Warning`) to `Information`.
To change it per environment, set `Logging__ApplicationInsights__LogLevel__Default`.

## Endpoints

| Method & path | Description |
| --- | --- |
| `GET /api/sites` | Sites published to Edge |
| `GET /api/sites/{site}/routes?language=` | Every route (page) of a site, for sitemaps or static generation |
| `GET /api/sites/{site}/dictionary?language=` | Dictionary phrases as key/value pairs |
| `GET /api/layout?path=/&site=&language=` | Rendered layout JSON for a route (404 if the route does not exist) |
| `GET /api/items?path=&language=` | An item and its fields, by path or ID (404 if not found) |

When Edge fails (an HTTP error or GraphQL errors), the API returns `502` with a ProblemDetails body.
Outbound calls use the standard resilience handler: retries, a circuit breaker and timeouts.

## Adding queries

Add the GraphQL document to `Sitecore/Queries.cs`. Then either add a typed method to `IExperienceEdgeClient`,
or call `QueryAsync<T>(query, variables)` directly and map the result.
