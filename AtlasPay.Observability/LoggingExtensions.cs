using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

namespace AtlasPay.Observability;

public static class LoggingExtensions
{
    public static ILoggingBuilder AddAtlasPayLogging(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.Services.PostConfigure<LoggerFilterOptions>(options =>
        {
            // Earlier rules let equally specific appsettings and environment overrides win.
            foreach (var category in new[]
            {
                "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.IdentityModel",
                "System.Net.Http.HttpClient", "Npgsql", "Confluent.Kafka"
            })
                options.Rules.Insert(0, new(null, category, LogLevel.Warning, null));

            // Database failures are reported by the request or worker handling them.
            foreach (var category in new[]
            {
                "Microsoft.EntityFrameworkCore.Database.Command",
                "Microsoft.EntityFrameworkCore.Database.Connection",
                "Microsoft.EntityFrameworkCore.Update"
            })
                options.Rules.Insert(0, new(null, category, LogLevel.Critical, null));
        });

        return logging.AddConsole(options => options.FormatterName = AtlasPayJsonFormatter.FormatterName)
            .AddConsoleFormatter<AtlasPayJsonFormatter, ConsoleFormatterOptions>();
    }
}
