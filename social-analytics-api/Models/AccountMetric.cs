namespace SocialAnalytics.Api.Models;

/// <summary>
/// A daily snapshot of a whole account (account-level totals for one day).
/// Used for growth charts. Fields a file does not contain stay empty:
/// Followers and Reach are nullable because "not in the file" is different from "zero".
/// </summary>
public class AccountMetric
{
    public int Id { get; set; }

    public int SocialAccountId { get; set; }

    public SocialAccount SocialAccount { get; set; } = null!;

    public DateOnly Date { get; set; }

    public long Views { get; set; }

    public long ProfileViews { get; set; }

    public long Likes { get; set; }

    public long Comments { get; set; }

    public long Shares { get; set; }

    public long Saves { get; set; }

    /// <summary>Unique people reached that day. Null when the file has no reach column.</summary>
    public long? Reach { get; set; }

    /// <summary>Total followers at the end of that day. Null when the file has no followers column.</summary>
    public long? Followers { get; set; }
}
