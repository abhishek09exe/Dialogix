using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Dialogix.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    // Centralizes "how do we get the logged-in user's id out of the JWT" so every
    // controller doesn't repeat the same claim-lookup + parsing logic.
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var subClaim = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Token is missing the 'sub' claim.");
        return Guid.Parse(subClaim);
    }
}
