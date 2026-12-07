using Arc.HealthChecks;
using Microsoft.Extensions.Options;

namespace Heart.Api.Sitecore;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSitecoreAI(this IServiceCollection services, IConfiguration configuration)
    {
        // No ValidateOnStart(): missing settings are reported by the readiness check instead of crashing startup.
        services.AddOptions<SitecoreOptions>()
            .Bind(configuration.GetSection(SitecoreOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.ContextId) || !string.IsNullOrWhiteSpace(o.ApiKey),
                $"Either {SitecoreOptions.SectionName}:ContextId or {SitecoreOptions.SectionName}:ApiKey must be configured.");

        services.AddHttpClient<IExperienceEdgeClient, ExperienceEdgeClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<SitecoreOptions>>().Value;
                if (!string.IsNullOrWhiteSpace(options.ApiKey))
                {
                    client.DefaultRequestHeaders.Add("sc_apikey", options.ApiKey);
                }
            })
            .AddStandardResilienceHandler();

        services.AddHealthChecks()
            .AddOptionsHealthCheck<SitecoreOptions>("sitecore-settings")
            .AddCheck<ExperienceEdgeHealthCheck>("experience-edge", tags: [HealthCheckTags.Dependency]);

        services.AddExceptionHandler<ExperienceEdgeExceptionHandler>();

        return services;
    }
}
