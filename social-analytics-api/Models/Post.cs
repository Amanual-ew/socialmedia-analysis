namespace SocialAnalytics.Api.Models;

/// <summary>A single post, reel, video or story published on a social account.</summary>
public class Post
{
    public int Id { get; set; }

    public int SocialAccountId { get; set; }

    public SocialAccount SocialAccount { get; set; } = null!;

    /// <summary>The platform's own id for the post. Used to avoid duplicates when re-importing.</summary>
    public string? ExternalId { get; set; }

    public PostType Type { get; set; } = PostType.Other;

    public string? Caption { get; set; }

    public DateTime PublishedAt { get; set; }

    public string? Url { get; set; }

    public List<PostMetric> Metrics { get; set; } = new();
}
