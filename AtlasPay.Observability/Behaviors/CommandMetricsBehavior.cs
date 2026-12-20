using AtlasPay.Observability.Metrics;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using CommandMetrics = AtlasPay.Observability.Metrics.Metrics;

namespace AtlasPay.Observability.Behaviors;

public sealed class CommandMetricsBehavior(
    CommandMetrics metrics,
    ILogger<CommandMetricsBehavior>? logger = null)
{
    public async Task<TResult> ExecuteAsync<TOperation, TResult>(
        TOperation operation,
        Func<CancellationToken, Task<TResult>> next,
        Func<Exception, CommandOutcome>? classifyException = null,
        Func<TResult, CommandOutcome>? classifyResult = null,
        CancellationToken ct = default)
        where TOperation : struct, Enum
    {
        var startedAt = Stopwatch.GetTimestamp();

        var outcome = CommandOutcome.Error;

        try
        {
            var result = await next(ct);

            outcome = classifyResult is null
                ? CommandOutcome.Success
                : ClassifySafely(
                    () => classifyResult(result),
                    CommandOutcome.Success);

            return result;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            outcome = CommandOutcome.Cancelled;

            throw;
        }
        catch (Exception ex)
        {
            outcome = classifyException is null
                ? CommandOutcome.Error
                : ClassifySafely(
                    () => classifyException(ex),
                    CommandOutcome.Error);

            throw;
        }
        finally
        {
            metrics.RecordCommand(
                operation,
                outcome,
                Stopwatch.GetElapsedTime(startedAt));
        }
    }

    private CommandOutcome ClassifySafely(
        Func<CommandOutcome> classifier,
        CommandOutcome fallback)
    {
        try
        {
            return classifier();
        }
        catch (Exception ex)
        {
            logger?.LogWarning(
                "Command outcome classification failed. " +
                "Exception type: {ExceptionType}",
                ex.GetType().Name);

            return fallback;
        }
    }
}