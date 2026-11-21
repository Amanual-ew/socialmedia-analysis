namespace SocialAnalytics.Api.Models;

/// <summary>
/// One account on one platform that belongs to a client
/// (for example the Instagram account of "Café Addis").
/// </summary>
public class SocialAccount
{
    public int Id { get; set; }

    public int ClientId { get; set; }

    public Client Client { get; set; } = null!;

    public Platform Platform { get; set; }

    /// <summary>Handle or page name, for example "cafe_addis".</summary>
    public string AccountName { get; set; } = string.Empty;

    /// <summary>The platform's own id for this account. Filled in when connecting through an API.</summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// Access token for API sync (phase 2). Must be encrypted at rest before real tokens are stored.
    /// </summary>
    public string? AccessToken { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Post> Posts { get; set; } = new();

    public List<AccountMetric> DailyMetrics { get; set; } = new();
}
