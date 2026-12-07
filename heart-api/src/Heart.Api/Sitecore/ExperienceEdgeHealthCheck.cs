using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Heart.Api.Sitecore;

/// <summary>
/// Verifies Experience Edge is reachable by running the (cheap) sites query. This performs I/O, so it is
/// registered with the Arc "dependency" tag: it runs on /healthz/ready and /healthz/validate, never on /healthz/live.
/// </summary>
internal sealed class ExperienceEdgeHealthCheck(
    IServiceProvider serviceProvider,
    ILogger<ExperienceEdgeHealthCheck> logger) : IHealthCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            // Resolved here rather than injected so invalid configuration surfaces as Unhealthy, not an activation error.
            var edge = serviceProvider.GetRequiredService<IExperienceEdgeClient>();
            var sites = await edge.GetSitesAsync(timeout.Token);

            return HealthCheckResult.Healthy($"Experience Edge is reachable ({sites.Count} sites).");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError("Experience Edge health check timed out after {Timeout}", Timeout);
            return HealthCheckResult.Unhealthy($"Experience Edge did not respond within {Timeout.TotalSeconds:0} seconds.");
        }
        catch (Exception ex)
        {
            // Deliberately not logging the Context ID or API key.
            logger.LogError(ex, "Experience Edge health check failed");
            return HealthCheckResult.Unhealthy("Cannot query Experience Edge.");
        }
    }
}
