using System.Diagnostics;

namespace AtlasPay.Observability.Tracing;

public sealed record TraceContext(
    string TraceParent,
    string? TraceState)
{
    public static TraceContext? CaptureCurrent()
    {
        var activity = Activity.Current;

        if (activity is null ||
            activity.IdFormat != ActivityIdFormat.W3C ||
            activity.Id is null)
        {
            return null;
        }

        return new TraceContext(
            activity.Id,
            activity.TraceStateString);
    }

    public bool TryRestore(out ActivityContext context)
    {
        return ActivityContext.TryParse(
            TraceParent,
            TraceState,
            isRemote: true,
            out context);
    }
}