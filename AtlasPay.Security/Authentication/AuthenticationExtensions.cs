
using AtlasPay.Security.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AtlasPay.Security.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddAtlasPayJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<JwtAuthenticationSettings>()
            .Bind(configuration.GetSection(
                JwtAuthenticationSettings.SectionName))
            .Validate(settings =>
                !string.IsNullOrWhiteSpace(settings.Authority)
                && !string.IsNullOrWhiteSpace(settings.Audience),
                "Invalid JWT authentication configuration.")
            .ValidateOnStart();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtAuthenticationSettings>>(
                (jwt, settingsAccessor) =>
                {
                    var settings = settingsAccessor.Value;

                    jwt.MapInboundClaims = false;
                    jwt.Authority = settings.Authority;

                    if (!string.IsNullOrWhiteSpace(settings.MetadataAddress))
                    {
                        jwt.MetadataAddress = settings.MetadataAddress;
                    }

                    jwt.Audience = settings.Audience;
                    jwt.RequireHttpsMetadata =
                        settings.RequireHttpsMetadata;

                    jwt.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidateAudience = true,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            NameClaimType = "preferred_username"
                        };
                });

        services.AddSingleton<IClaimsTransformation, KeycloakRolesClaimsTransformation>();

        return services;
    }
}
