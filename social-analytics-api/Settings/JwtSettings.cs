namespace SocialAnalytics.Api.Settings;

/// <summary>Settings for signing and validating JWT login tokens. Bound from the "Jwt" section of appsettings.</summary>
public class JwtSettings
{
    /// <summary>
    /// Secret used to sign tokens. Must be at least 32 characters.
    /// Never commit a real key: use user-secrets or an environment variable (Jwt__Key) outside development.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "SocialAnalytics.Api";

    public string Audience { get; set; } = "SocialAnalytics.Web";

    /// <summary>How long a token stays valid, in minutes.</summary>
    public int ExpiryMinutes { get; set; } = 120;
}
