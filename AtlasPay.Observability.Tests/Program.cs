using System.Diagnostics;
using System.Text.Json;
using AtlasPay.Observability;
using Microsoft.Extensions.Logging;

using var activity = new Activity("gateway").Start();
var original = Console.Out;
using var output = new StringWriter();
Console.SetOut(output);
try
{
    using var factory = LoggerFactory.Create(builder => builder.AddAtlasPayLogging());
    var logger = factory.CreateLogger("Microsoft.AspNetCore.Server.Kestrel");
    try
    {
        throw new InvalidOperationException("Writing to the response body is invalid for status code 204.",
            new IOException("stream closed\nby peer"));
    }
    catch (InvalidOperationException error)
    {
        logger.LogError(new EventId(13, "ApplicationError"), error, "Request failed with HTTP {StatusCode}", 204);
    }

    logger.LogWarning(new Exception("Authorization: Bearer hidden-value"),
        "Payment {Amount} failed with {Password} and {Token}", 123.45m, "hidden-password", "hidden-token");
}
finally
{
    Console.SetOut(original);
}

var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
Check(lines.Length == 2);
using var document = JsonDocument.Parse(lines[0]);
var log = document.RootElement;
Check(log.GetProperty("EventId").GetInt32() == 13);
Check(log.GetProperty("EventName").GetString() == "ApplicationError");
Check(log.GetProperty("TraceId").GetString() == activity.TraceId.ToHexString());
Check(log.GetProperty("SpanId").GetString() == activity.SpanId.ToHexString());
Check(log.GetProperty("Message").GetString() == "Request failed with HTTP 204");
Check(log.GetProperty("MessageTemplate").GetString() == "Request failed with HTTP {StatusCode}");
Check(log.GetProperty("Properties").GetProperty("StatusCode").GetInt32() == 204);
var exception = log.GetProperty("Exception");
Check(exception.GetProperty("Message").GetString()!.EndsWith("204."));
Check(exception.GetProperty("Type").GetString() == "System.InvalidOperationException");
Check(exception.GetProperty("StackTrace").GetString()!.Length > 0);
Check(exception.GetProperty("InnerException").GetProperty("Message").GetString() == "stream closed\nby peer");
Check(!lines[1].Contains("hidden-") && !lines[1].Contains("123.45"));
Console.WriteLine("Structured logging checks passed.");

static void Check(bool condition, [System.Runtime.CompilerServices.CallerArgumentExpression("condition")] string? expression = null)
{
    if (!condition) throw new Exception(expression);
}
