using AtlasPay.Observability.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using CommandMetrics = AtlasPay.Observability.Metrics.Metrics;

namespace AtlasPay.Observability;

public static class DependencyInjection
{
    public static IServiceCollection AddAtlasPayObservability(
        this IServiceCollection services)
    {
        services.AddMetrics();

        services.TryAddSingleton<CommandMetrics>();
        services.TryAddSingleton<Metrics.WorkerMetrics>();
        services.TryAddSingleton<CommandMetricsBehavior>();

        return services;
    }
}