namespace Dialogix.Infrastructure.Auth;

// Bound from the "Jwt" configuration section. Key/Issuer/Audience come from
// User Secrets in dev (never appsettings.json) since Key is a signing secret.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 60;
}
