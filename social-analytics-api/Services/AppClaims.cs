namespace SocialAnalytics.Api.Services;

/// <summary>Short claim names used inside our JWTs. Used both when creating and when reading tokens.</summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
}
