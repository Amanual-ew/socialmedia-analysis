namespace SocialAnalytics.Api.Models;

/// <summary>
/// A brand or customer the manager works for (for example "Café Addis").
/// Groups that brand's accounts across Instagram, TikTok and Facebook so
/// brands can be compared with each other.
/// </summary>
public class Client
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public string? Industry { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<SocialAccount> Accounts { get; set; } = new();
}
