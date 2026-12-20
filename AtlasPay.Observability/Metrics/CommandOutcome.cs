namespace AtlasPay.Observability.Metrics;

public enum CommandOutcome
{
    Success,
    Rejected,
    Error,
    Cancelled,
    Replayed
}