using System.ComponentModel.DataAnnotations;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Dtos;

public class CreateAccountRequest
{
    [Range(1, int.MaxValue)]
    public int ClientId { get; set; }

    /// <summary>"Instagram", "TikTok" or "Facebook". Nullable so a missing value is rejected instead of defaulting.</summary>
    [Required]
    public Platform? Platform { get; set; }

    /// <summary>The handle or page name, for example "cafe_addis". A leading @ is removed.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public string AccountName { get; set; } = string.Empty;
}

public class UpdateAccountRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string AccountName { get; set; } = string.Empty;
}

public record AccountDto(
    int Id,
    int ClientId,
    string ClientName,
    Platform Platform,
    string AccountName,
    DateTime CreatedAt);
