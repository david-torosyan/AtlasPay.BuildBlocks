using OpenTelemetry.Exporter;
using OpenTelemetry.Trace;

namespace AtlasPay.Observability.Tracing;

public static class TracingExtensions
{
    public static TracerProviderBuilder AddAtlasPayTracing(
        this TracerProviderBuilder tracing,
        string endpoint,
        double samplingRatio = 1.0,
        OtlpExportProtocol protocol = OtlpExportProtocol.HttpProtobuf)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);

        if (!double.IsFinite(samplingRatio) ||
            samplingRatio < 0 ||
            samplingRatio > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(samplingRatio));
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            throw new ArgumentException(
                "The OTLP endpoint must be a valid HTTP or HTTPS URL.",
                nameof(endpoint));
        }

        return tracing
            .AddSource(AtlasPayActivitySource.Name)
            .SetSampler(
                new ParentBasedSampler(
                    new TraceIdRatioBasedSampler(samplingRatio)))
            .AddOtlpExporter(options =>
            {
                options.Endpoint = uri;
                options.Protocol = protocol;
            });
    }
}