using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services;

public interface ITokenService
{
    /// <summary>Creates a signed JWT for the user and returns it with its expiry time (UTC).</summary>
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
