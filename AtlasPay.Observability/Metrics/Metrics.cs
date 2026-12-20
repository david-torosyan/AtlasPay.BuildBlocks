using System.Diagnostics.Metrics;

namespace AtlasPay.Observability.Metrics;

public sealed class Metrics
{
    public const string MeterName = "AtlasPay.Observability";

    private readonly Counter<long> _commandExecutions;
    private readonly Histogram<double> _commandDuration;

    public Metrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _commandExecutions = meter.CreateCounter<long>(
            name: "atlaspay.command.executions",
            unit: "{execution}",
            description: "Command invocations by outcome");

        _commandDuration = meter.CreateHistogram<double>(
            name: "atlaspay.command.duration",
            unit: "s",
            description: "Elapsed command execution time");
    }

    internal void RecordCommand<TOperation>(
        TOperation operation,
        CommandOutcome outcome,
        TimeSpan duration)
        where TOperation : struct, Enum
    {
        var operationTag = new KeyValuePair<string, object?>(
            "operation",
            operation.ToString());

        var outcomeTag = new KeyValuePair<string, object?>(
            "outcome",
            outcome.ToString().ToLowerInvariant());

        _commandExecutions.Add(
            1,
            operationTag,
            outcomeTag);

        _commandDuration.Record(
            duration.TotalSeconds,
            operationTag,
            outcomeTag);
    }
}