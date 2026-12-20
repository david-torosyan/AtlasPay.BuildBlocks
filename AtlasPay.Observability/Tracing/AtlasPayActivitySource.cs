using System.Diagnostics;

namespace AtlasPay.Observability.Tracing;

public static class AtlasPayActivitySource
{
    public const string Name = "AtlasPay.Observability";

    public static readonly ActivitySource Source = new(Name);
}