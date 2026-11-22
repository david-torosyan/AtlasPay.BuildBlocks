
using AtlasPay.Security.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Json;

namespace AtlasPay.Security.Authorization;

public sealed class KeycloakRolesClaimsTransformation(
    IOptions<JwtAuthenticationSettings> options)
    : IClaimsTransformation
{
    private readonly string _clientId = options.Value.Audience;

    public Task<ClaimsPrincipal> TransformAsync(
        ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity
            || !identity.IsAuthenticated)
            return Task.FromResult(principal);

        AddRealmRoles(identity);
        AddClientRoles(identity);

        return Task.FromResult(principal);
    }

    private static void AddRealmRoles(ClaimsIdentity identity)
    {
        var claim = identity.FindFirst("realm_access");

        if (claim is null)
            return;

        AddRoles(identity, claim.Value);
    }

    private void AddClientRoles(ClaimsIdentity identity)
    {
        var claim = identity.FindFirst("resource_access");

        if (claim is null)
            return;

        using var document = JsonDocument.Parse(claim.Value);

        if (!document.RootElement.TryGetProperty(
                _clientId, out var client))
            return;

        AddRoles(identity, client.GetRawText());
    }

    private static void AddRoles(
        ClaimsIdentity identity,
        string json)
    {
        using var document = JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty(
                "roles", out var roles))
            return;

        foreach (var role in roles.EnumerateArray())
        {
            var roleName = role.GetString();

            if (string.IsNullOrWhiteSpace(roleName))
                continue;

            if (!identity.HasClaim(ClaimTypes.Role, roleName))
            {
                identity.AddClaim(new Claim(
                    ClaimTypes.Role,
                    roleName));
            }
        }
    }
}
