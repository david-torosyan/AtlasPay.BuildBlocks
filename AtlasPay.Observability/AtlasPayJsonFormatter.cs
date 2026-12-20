using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace AtlasPay.Observability;

internal sealed class AtlasPayJsonFormatter() : ConsoleFormatter(FormatterName)
{
    public const string FormatterName = "atlaspay";

    public override void Write<TState>(in LogEntry<TState> entry,
        IExternalScopeProvider? scopes, TextWriter writer)
    {
        var activity = Activity.Current;
        var properties = new Dictionary<string, object?>();
        string? template = null;
        var redacted = false;
        if (entry.State is IEnumerable<KeyValuePair<string, object?>> state)
        {
            foreach (var (key, value) in state)
            {
                if (key == "{OriginalFormat}")
                    template = value as string;
                else if (IsSafeProperty(key, value))
                    properties[key] = value;
                else
                {
                    properties[key] = Redacted;
                    redacted = true;
                }
            }
        }

        // Check literal text separately so sensitive placeholder names can remain in the template.
        if (template != null && Sensitive.IsMatch(Placeholder.Replace(template, "")))
            template = Redacted;

        // Never run the original formatter over unreviewed values.
        var message = redacted
            ? template == null ? Redacted : Placeholder.Replace(template, match =>
                properties.TryGetValue(match.Groups[1].Value, out var value) ? value?.ToString() ?? "(null)" : Redacted)
            : entry.Formatter(entry.State, entry.Exception);

        writer.WriteLine(JsonSerializer.Serialize(new
        {
            Timestamp = DateTime.UtcNow,
            LogLevel = entry.LogLevel.ToString(),
            entry.Category,
            EventId = entry.EventId.Id,
            EventName = entry.EventId.Name,
            Message = Sanitize(message),
            MessageTemplate = template,
            Properties = properties,
            Exception = Describe(entry.Exception),
            TraceId = activity?.TraceId.ToHexString(),
            SpanId = activity?.SpanId.ToHexString()
        }));
    }

    private const string Redacted = "[REDACTED]";
    private static readonly Regex Placeholder = new(@"\{([^{}:,]+)(?:[,:][^{}]*)?\}", RegexOptions.NonBacktracking);
    // Free text (especially exception messages) can contain entire payloads.
    // Drop the whole field when it appears sensitive instead of guessing value boundaries.
    private static readonly Regex Sensitive = new(
        @"\b(bearer|basic)\s+|password|passwd|\bpwd\b|secret|credential|token|authorization|api[_-]?key|" +
        @"(?:access|refresh)[_-]?key|private key|client[_-]?id\s*[:=]|connectionstring|user id\s*=|[?&]\w+=|://[^/\s]+@|\S+@\S+\.\S+|eyJ[\w-]+\.|" +
        @"\b\d(?:[ -]?\d){11,18}\b|\b(iban|cvv|cvc|pin|pan|amount|balance|salary|account|card)\w*\b|\p{Sc}\s*\d",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static string Sanitize(string text) => Sensitive.IsMatch(text) ? Redacted : text;

    private static bool IsSafeProperty(string key, object? value) => key switch
    {
        "Attempt" or "MaxRetries" or "Count" or "StatusCode" or "Offset" => value is int or long,
        "EventId" or "MessageId" or "DeliveryId" => value is Guid or long or int,
        "ExceptionType" or "ConnectionId" or "TraceIdentifier" or "RequestId" or "EnvName" => value is string text && !Sensitive.IsMatch(text),
        _ => false
    };

    private static object? Describe(Exception? error, int depth = 0) =>
        error == null || depth >= 5 ? null : new
        {
            Type = error.GetType().FullName,
            Message = Sanitize(error.Message),
            error.HResult,
            StackTrace = new StackTrace(error, false).ToString(),
            InnerException = Describe(error.InnerException, depth + 1),
            AdditionalInnerExceptions = error is AggregateException aggregate
                ? aggregate.InnerExceptions.Skip(1).Select(inner => Describe(inner, depth + 1)).ToArray()
                : null
        };
}
