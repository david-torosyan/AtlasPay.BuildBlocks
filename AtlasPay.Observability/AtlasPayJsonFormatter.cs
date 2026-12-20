using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace AtlasPay.Observability;

// The stock JSON formatter renders arbitrary scopes, exception messages and state
// before serialization. Only render reviewed application fields at this boundary.
internal sealed class AtlasPayJsonFormatter() : ConsoleFormatter(FormatterName)
{
    public const string FormatterName = "atlaspay";

    public override void Write<TState>(in LogEntry<TState> entry,
        IExternalScopeProvider? scopes, TextWriter writer)
    {
        var activity = Activity.Current;
        var properties = new Dictionary<string, object?>();
        var application = entry.Category.StartsWith("AtlasPay.", StringComparison.Ordinal);
        var message = entry.EventId.Name ?? entry.Exception?.GetType().Name ?? "Framework event";
        if ((application || entry.Category == "Microsoft.Hosting.Lifetime") &&
            entry.State is IEnumerable<KeyValuePair<string, object?>> state)
        {
            string? template = null;
            var safe = true;
            foreach (var (key, value) in state)
            {
                if (key == "{OriginalFormat}")
                    template = value as string;
                else if (IsSafeProperty(key, value))
                    properties[key] = value;
                else
                    safe = false;
            }

            if (template != null)
                message = safe ? entry.Formatter(entry.State, null) : template;
        }

        writer.WriteLine(JsonSerializer.Serialize(new
        {
            Timestamp = DateTime.UtcNow,
            LogLevel = entry.LogLevel.ToString(),
            entry.Category,
            EventId = entry.EventId.Id,
            Message = message,
            Properties = properties,
            Exception = Describe(entry.Exception),
            TraceId = activity?.TraceId.ToHexString(),
            SpanId = activity?.SpanId.ToHexString()
        }));
    }

    private static bool IsSafeProperty(string key, object? value) => key switch
    {
        "Attempt" or "MaxRetries" or "Count" or "StatusCode" or "Offset" => value is int or long,
        "EventId" or "MessageId" or "DeliveryId" => value is Guid or long or int,
        "ExceptionType" => value is string,
        _ => false
    };

    private static object? Describe(Exception? error, int depth = 0) =>
        error == null || depth >= 5 ? null : new
        {
            Type = error.GetType().FullName,
            error.HResult,
            StackTrace = new StackTrace(error, false).ToString(),
            InnerException = Describe(error.InnerException, depth + 1)
        };
}
