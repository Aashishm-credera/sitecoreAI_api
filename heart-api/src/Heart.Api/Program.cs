using Arc.HealthChecks;
using Heart.Api.Endpoints;
using Heart.Api.Sitecore;

var builder = WebApplication.CreateBuilder(args);

// Application Insights is only enabled when a connection string is configured, so local runs stay quiet.
var applicationInsightsConnectionString =
    builder.Configuration["ApplicationInsights:ConnectionString"] ??
    builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];

if (!string.IsNullOrWhiteSpace(applicationInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
        options.ConnectionString = applicationInsightsConnectionString);
}

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSitecoreAI(builder.Configuration);

var cacheSeconds = builder.Configuration.GetValue<int?>($"{SitecoreOptions.SectionName}:CacheSeconds") ?? 60;
builder.Services.AddOutputCache(options =>
    options.AddPolicy(ContentEndpoints.CachePolicy, policy =>
    {
        if (cacheSeconds > 0)
        {
            policy.Expire(TimeSpan.FromSeconds(cacheSeconds));
        }
        else
        {
            policy.NoCache();
        }
    }));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .WithMethods("GET")));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseOutputCache();

app.MapGet("/", () => TypedResults.Ok(new
    {
        service = "Heart API",
        endpoints = new[]
        {
            "/healthz/live",
            "/healthz/ready",
            "/healthz/validate",
            "/api/sites",
            "/api/sites/{site}/routes",
            "/api/sites/{site}/dictionary",
            "/api/layout?path=/",
            "/api/items?path={item-path-or-id}",
        },
        openApi = app.Environment.IsDevelopment() ? "/openapi/v1.json" : null,
    }))
    .ExcludeFromDescription();

// Dataweavers Arc health endpoints: /healthz/live (no checks), /healthz/ready and /healthz/validate (all checks).
app.MapArcHealthChecks();
app.MapContentEndpoints();

app.Run();
