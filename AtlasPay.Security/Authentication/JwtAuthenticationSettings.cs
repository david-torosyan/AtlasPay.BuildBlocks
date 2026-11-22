
namespace AtlasPay.Security.Authentication;

public sealed class JwtAuthenticationSettings
{
    public const string SectionName = "Authentication";

    public string Authority { get; set; } = string.Empty;

    public string? MetadataAddress { get; set; }

    public string Audience { get; set; } = string.Empty;

    public bool RequireHttpsMetadata { get; set; } = true;
}
