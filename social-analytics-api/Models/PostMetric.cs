namespace SocialAnalytics.Api.Models;

/// <summary>
/// A snapshot of one post's numbers on one day.
/// Stored as separate rows (not overwritten) so we can chart how a post performs over time.
/// </summary>
public class PostMetric
{
    public int Id { get; set; }

    public int PostId { get; set; }

    public Post Post { get; set; } = null!;

    /// <summary>The day these numbers were captured.</summary>
    public DateOnly CapturedOn { get; set; }

    public long Views { get; set; }

    public long Reach { get; set; }

    public long Likes { get; set; }

    public long Comments { get; set; }

    public long Shares { get; set; }

    public long Saves { get; set; }
}
