using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Analytics;

/// <summary>Everything the calculator needs for one request, loaded from the database in a few queries.</summary>
public class AnalyticsData
{
    public List<AccountInfo> Accounts { get; init; } = new();
    public List<DailyFact> Daily { get; init; } = new();
    public List<PostFact> Posts { get; init; } = new();

    /// <summary>
    /// Loads the accounts of the logged-in user (optionally limited to some customers or one platform)
    /// with their daily numbers and posts between loadFrom and loadTo.
    /// Posts use their latest snapshot.
    /// </summary>
    public static async Task<AnalyticsData> LoadAsync(
        AppDbContext db,
        int userId,
        DateOnly loadFrom,
        DateOnly loadTo,
        IEnumerable<int>? clientIds = null,
        Platform? platform = null,
        CancellationToken ct = default)
    {
        var accountQuery = db.SocialAccounts
            .AsNoTracking()
            .Where(a => a.Client.UserId == userId);

        if (clientIds is not null)
        {
            var ids = clientIds.ToList();

            if (ids.Count > 0)
            {
                accountQuery = accountQuery.Where(a => ids.Contains(a.ClientId));
            }
        }

        if (platform.HasValue)
        {
            var wanted = platform.Value;
            accountQuery = accountQuery.Where(a => a.Platform == wanted);
        }

        var accounts = await accountQuery
            .OrderBy(a => a.Client.Name)
            .ThenBy(a => a.Platform)
            .Select(a => new AccountInfo(a.Id, a.ClientId, a.Client.Name, a.Platform, a.AccountName))
            .ToListAsync(ct);

        if (accounts.Count == 0)
        {
            return new AnalyticsData { Accounts = accounts };
        }

        var accountIds = accounts.Select(a => a.AccountId).ToList();

        var daily = await db.AccountMetrics
            .AsNoTracking()
            .Where(m => accountIds.Contains(m.SocialAccountId) && m.Date >= loadFrom && m.Date <= loadTo)
            .Select(m => new DailyFact(
                m.SocialAccountId,
                m.Date,
                m.Views,
                m.ProfileViews,
                m.Likes,
                m.Comments,
                m.Shares,
                m.Saves,
                m.Followers))
            .ToListAsync(ct);

        var fromUtc = DateTime.SpecifyKind(loadFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toUtcExclusive = DateTime.SpecifyKind(loadTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var posts = await db.Posts
            .AsNoTracking()
            .Where(p => accountIds.Contains(p.SocialAccountId) && p.PublishedAt >= fromUtc && p.PublishedAt < toUtcExclusive)
            .Select(p => new { p.Id, p.SocialAccountId, p.PublishedAt, p.Type, p.Caption, p.Url })
            .ToListAsync(ct);

        var postIds = posts.Select(p => p.Id).ToList();

        var snapshots = postIds.Count == 0
            ? new List<PostMetric>()
            : await db.PostMetrics.AsNoTracking().Where(m => postIds.Contains(m.PostId)).ToListAsync(ct);

        // The latest snapshot of each post holds its current totals.
        var latest = snapshots
            .GroupBy(m => m.PostId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.CapturedOn).First());

        var postFacts = posts.Select(p =>
        {
            latest.TryGetValue(p.Id, out var m);

            return new PostFact(
                p.Id,
                p.SocialAccountId,
                p.PublishedAt,
                p.Type,
                p.Caption,
                p.Url,
                m?.Views ?? 0,
                m?.Likes ?? 0,
                m?.Comments ?? 0,
                m?.Shares ?? 0,
                m?.Saves ?? 0);
        }).ToList();

        return new AnalyticsData
        {
            Accounts = accounts,
            Daily = daily,
            Posts = postFacts
        };
    }
}
