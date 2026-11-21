using System.Security.Claims;
using SocialAnalytics.Api.Services;

namespace SocialAnalytics.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the id of the logged-in user, read from the "sub" claim of their JWT.
    /// Returns 0 if the claim is missing, which matches no user, so queries return nothing.
    /// Only use this on endpoints marked [Authorize].
    /// </summary>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(AppClaims.UserId)?.Value;
        return int.TryParse(value, out var id) ? id : 0;
    }
}
