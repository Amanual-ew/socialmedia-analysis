using System.Globalization;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Analytics;

/// <summary>
/// All the analysis maths, with no database access, so it is easy to reason about and to test.
///
/// Definitions:
///  - Interactions = likes + comments + shares + saves.
///  - Engagement rate = interactions / views x 100.
///  - Virality rate = shares / views x 100 (how much content gets passed on).
///  - Views change = views in the period compared with the previous period of the same length.
///  - Where an account has daily numbers they are used. Otherwise its posts are used, counted on their publish day.
///    (Using both would count the same views twice.)
/// </summary>
public static class AnalyticsCalculator
{
    /// <summary>Metrics that can be requested as a time series.</summary>
    public static readonly string[] SeriesMetrics =
    {
        "views", "likes", "comments", "shares", "saves", "interactions", "engagementRate", "viralityRate", "followers"
    };

    // -----------------------------------------------------------------------------------------
    // Periods and basic maths
    // -----------------------------------------------------------------------------------------

    public static PeriodDto MakePeriod(DateOnly from, DateOnly to)
    {
        var days = to.DayNumber - from.DayNumber + 1;
        return new PeriodDto(from, to, from.AddDays(-days), from.AddDays(-1));
    }

    public static int PeriodDays(PeriodDto period) => period.To.DayNumber - period.From.DayNumber + 1;

    /// <summary>numerator / denominator as a percentage with 2 decimals, or null when the denominator is 0.</summary>
    public static double? Rate(long numerator, long denominator) =>
        denominator > 0 ? Math.Round(numerator * 100.0 / denominator, 2) : (double?)null;

    // -----------------------------------------------------------------------------------------
    // Activity
    // -----------------------------------------------------------------------------------------

    /// <summary>Turns the loaded data into one list of activity rows (daily rows or per-post rows, never both).</summary>
    public static List<ActivityPoint> BuildActivity(AnalyticsData data)
    {
        var dailyByAccount = data.Daily
            .GroupBy(d => d.AccountId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var postsByAccount = data.Posts
            .GroupBy(p => p.AccountId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var points = new List<ActivityPoint>();

        foreach (var account in data.Accounts)
        {
            if (dailyByAccount.TryGetValue(account.AccountId, out var rows))
            {
                points.AddRange(rows.Select(r => new ActivityPoint(
                    account.AccountId, r.Date, r.Views, r.Likes, r.Comments, r.Shares, r.Saves, 0)));
            }
            else if (postsByAccount.TryGetValue(account.AccountId, out var posts))
            {
                points.AddRange(posts.Select(p => new ActivityPoint(
                    account.AccountId, DateOnly.FromDateTime(p.PublishedAt), p.Views, p.Likes, p.Comments, p.Shares, p.Saves, 1)));
            }
        }

        return points;
    }

    private sealed record Totals(long Views, long Likes, long Comments, long Shares, long Saves, int Posts)
    {
        public long Interactions => Likes + Comments + Shares + Saves;
    }

    private static Totals Sum(IEnumerable<ActivityPoint> points, DateOnly from, DateOnly to)
    {
        long views = 0, likes = 0, comments = 0, shares = 0, saves = 0;
        var posts = 0;

        foreach (var p in points)
        {
            if (p.Date < from || p.Date > to)
            {
                continue;
            }

            views += p.Views;
            likes += p.Likes;
            comments += p.Comments;
            shares += p.Shares;
            saves += p.Saves;
            posts += p.Posts;
        }

        return new Totals(views, likes, comments, shares, saves, posts);
    }

    /// <summary>Totals, rates and changes for a set of activity rows over a period.</summary>
    public static MetricsSummary Summarize(
        IEnumerable<ActivityPoint> points,
        PeriodDto period,
        long? followersStart,
        long? followersEnd)
    {
        var list = points as IReadOnlyCollection<ActivityPoint> ?? points.ToList();

        var current = Sum(list, period.From, period.To);
        var previous = Sum(list, period.PreviousFrom, period.PreviousTo);

        double? viewsChange = previous.Views > 0
            ? Math.Round((current.Views - previous.Views) * 100.0 / previous.Views, 1)
            : (double?)null;

        long? growth = null;
        double? growthPct = null;

        if (followersStart.HasValue && followersEnd.HasValue)
        {
            growth = followersEnd.Value - followersStart.Value;

            if (followersStart.Value > 0)
            {
                growthPct = Math.Round(growth.Value * 100.0 / followersStart.Value, 2);
            }
        }

        return new MetricsSummary(
            current.Views,
            current.Likes,
            current.Comments,
            current.Shares,
            current.Saves,
            current.Interactions,
            current.Posts,
            Rate(current.Interactions, current.Views),
            Rate(current.Shares, current.Views),
            viewsChange,
            followersStart,
            followersEnd,
            growth,
            growthPct);
    }

    public static MetricsSummary EmptySummary(PeriodDto period) =>
        Summarize(Array.Empty<ActivityPoint>(), period, null, null);

    // -----------------------------------------------------------------------------------------
    // Followers
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Followers at the start and end of the period for one account.
    /// Start is the last known value before the period (or the first value inside it); end is the last known value up to the end.
    /// Returns nulls when the files had no followers column.
    /// </summary>
    public static (long? Start, long? End) FollowerRange(IEnumerable<DailyFact> rows, DateOnly from, DateOnly to)
    {
        var known = rows
            .Where(r => r.Followers.HasValue)
            .OrderBy(r => r.Date)
            .ToList();

        if (known.Count == 0)
        {
            return (null, null);
        }

        var end = known.LastOrDefault(r => r.Date <= to);

        if (end is null)
        {
            return (null, null);
        }

        var start = known.LastOrDefault(r => r.Date < from) ?? known.FirstOrDefault(r => r.Date >= from);

        if (start is null)
        {
            return (null, null);
        }

        return (start.Followers, end.Followers);
    }

    private static (long? Start, long? End) SumFollowers(IEnumerable<(long? Start, long? End)> ranges)
    {
        long start = 0;
        long end = 0;
        var any = false;

        foreach (var (s, e) in ranges)
        {
            if (s.HasValue && e.HasValue)
            {
                start += s.Value;
                end += e.Value;
                any = true;
            }
        }

        if (!any)
        {
            return (null, null);
        }

        return (start, end);
    }

    // -----------------------------------------------------------------------------------------
    // Customers and platforms
    // -----------------------------------------------------------------------------------------

    /// <summary>One summary per customer (with a summary per platform), ranked by views and by engagement rate.</summary>
    public static List<CustomerSummary> BuildCustomers(AnalyticsData data, PeriodDto period)
    {
        var points = BuildActivity(data);
        var customers = new List<CustomerSummary>();

        foreach (var group in data.Accounts.GroupBy(a => a.ClientId))
        {
            var first = group.First();
            var accountIds = group.Select(a => a.AccountId).ToHashSet();

            var platforms = new List<PlatformSummary>();
            var ranges = new List<(long? Start, long? End)>();

            foreach (var account in group.OrderBy(a => a.Platform))
            {
                var accountPoints = points.Where(p => p.AccountId == account.AccountId).ToList();
                var dailyRows = data.Daily.Where(d => d.AccountId == account.AccountId).ToList();
                var range = FollowerRange(dailyRows, period.From, period.To);
                ranges.Add(range);

                var source = dailyRows.Count > 0 ? "daily" : "posts";

                platforms.Add(new PlatformSummary(
                    account.Platform,
                    account.AccountId,
                    account.AccountName,
                    source,
                    Summarize(accountPoints, period, range.Start, range.End)));
            }

            var customerPoints = points.Where(p => accountIds.Contains(p.AccountId)).ToList();
            var followers = SumFollowers(ranges);

            customers.Add(new CustomerSummary(
                first.ClientId,
                first.ClientName,
                Summarize(customerPoints, period, followers.Start, followers.End),
                platforms,
                0,
                null));
        }

        var viewsRank = customers
            .OrderByDescending(c => c.Total.Views)
            .Select((c, index) => (c.ClientId, Rank: index + 1))
            .ToDictionary(x => x.ClientId, x => x.Rank);

        var engagementRank = customers
            .Where(c => c.Total.EngagementRate.HasValue)
            .OrderByDescending(c => c.Total.EngagementRate!.Value)
            .Select((c, index) => (c.ClientId, Rank: index + 1))
            .ToDictionary(x => x.ClientId, x => x.Rank);

        return customers
            .Select(c => c with
            {
                RankByViews = viewsRank[c.ClientId],
                RankByEngagement = engagementRank.TryGetValue(c.ClientId, out var rank) ? rank : (int?)null
            })
            .OrderBy(c => c.RankByViews)
            .ToList();
    }

    // -----------------------------------------------------------------------------------------
    // Posts
    // -----------------------------------------------------------------------------------------

    private static bool InPeriod(DateTime publishedAt, PeriodDto period)
    {
        var day = DateOnly.FromDateTime(publishedAt);
        return day >= period.From && day <= period.To;
    }

    public static List<PostSummaryDto> TopPosts(AnalyticsData data, PeriodDto period, int take)
    {
        var platformByAccount = data.Accounts.ToDictionary(a => a.AccountId, a => a.Platform);

        return data.Posts
            .Where(p => InPeriod(p.PublishedAt, period))
            .OrderByDescending(p => p.Likes + p.Comments + p.Shares + p.Saves)
            .ThenByDescending(p => p.Views)
            .Take(take)
            .Select(p =>
            {
                var interactions = p.Likes + p.Comments + p.Shares + p.Saves;

                return new PostSummaryDto(
                    p.PostId,
                    platformByAccount[p.AccountId],
                    p.Type,
                    Shorten(p.Caption),
                    p.Url,
                    p.PublishedAt,
                    p.Views,
                    interactions,
                    Rate(interactions, p.Views),
                    Rate(p.Shares, p.Views));
            })
            .ToList();
    }

    /// <summary>Performance by kind of post (reel, image, video ...) across all platforms of the customer.</summary>
    public static List<PostTypeSummary> PostTypes(AnalyticsData data, PeriodDto period)
    {
        return data.Posts
            .Where(p => InPeriod(p.PublishedAt, period))
            .GroupBy(p => p.Type)
            .Select(g =>
            {
                var views = g.Sum(p => p.Views);
                var interactions = g.Sum(p => p.Likes + p.Comments + p.Shares + p.Saves);
                var count = g.Count();

                return new PostTypeSummary(g.Key, count, views, Math.Round(views / (double)count, 0), Rate(interactions, views));
            })
            .OrderByDescending(t => t.EngagementRate ?? -1)
            .ToList();
    }

    private static string? Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var singleLine = text.Replace("\r", " ").Replace("\n", " ").Trim();

        return singleLine.Length <= 140 ? singleLine : singleLine[..140] + "...";
    }

    // -----------------------------------------------------------------------------------------
    // Time series
    // -----------------------------------------------------------------------------------------

    /// <summary>The Monday of the week, or the date itself for daily buckets.</summary>
    private static DateOnly BucketStart(DateOnly date, bool weekly) =>
        weekly ? date.AddDays(-(((int)date.DayOfWeek + 6) % 7)) : date;

    private static List<DateOnly> Buckets(DateOnly from, DateOnly to, bool weekly)
    {
        var step = weekly ? 7 : 1;
        var buckets = new List<DateOnly>();

        for (var d = BucketStart(from, weekly); d <= to; d = d.AddDays(step))
        {
            buckets.Add(d);
        }

        return buckets;
    }

    private static double? MetricValue(string metric, long views, long likes, long comments, long shares, long saves)
    {
        var interactions = likes + comments + shares + saves;

        switch (metric)
        {
            case "views": return views;
            case "likes": return likes;
            case "comments": return comments;
            case "shares": return shares;
            case "saves": return saves;
            case "interactions": return interactions;
            case "engagementRate": return Rate(interactions, views);
            case "viralityRate": return Rate(shares, views);
            default: return null;
        }
    }

    /// <summary>
    /// One value per day or per week (weeks start on Monday). Counts are summed, rates are recalculated from the
    /// summed counts. Empty buckets are included so charts have no gaps.
    /// </summary>
    public static List<SeriesPointDto> BuildSeries(
        string metric,
        bool weekly,
        DateOnly from,
        DateOnly to,
        IEnumerable<ActivityPoint> points)
    {
        var byBucket = points
            .Where(p => p.Date >= from && p.Date <= to)
            .GroupBy(p => BucketStart(p.Date, weekly))
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<SeriesPointDto>();

        foreach (var bucket in Buckets(from, to, weekly))
        {
            long views = 0, likes = 0, comments = 0, shares = 0, saves = 0;

            if (byBucket.TryGetValue(bucket, out var items))
            {
                views = items.Sum(p => p.Views);
                likes = items.Sum(p => p.Likes);
                comments = items.Sum(p => p.Comments);
                shares = items.Sum(p => p.Shares);
                saves = items.Sum(p => p.Saves);
            }

            result.Add(new SeriesPointDto(bucket, MetricValue(metric, views, likes, comments, shares, saves)));
        }

        return result;
    }

    /// <summary>
    /// Total followers per day or week, adding up the accounts that have follower numbers.
    /// Each account counts with its last known value up to the end of the bucket.
    /// </summary>
    public static List<SeriesPointDto> BuildFollowerSeries(
        bool weekly,
        DateOnly from,
        DateOnly to,
        IEnumerable<IReadOnlyList<DailyFact>> rowsPerAccount)
    {
        var accounts = rowsPerAccount
            .Select(rows => rows.Where(r => r.Followers.HasValue).OrderBy(r => r.Date).ToList())
            .Where(rows => rows.Count > 0)
            .ToList();

        var step = weekly ? 7 : 1;
        var result = new List<SeriesPointDto>();

        foreach (var bucket in Buckets(from, to, weekly))
        {
            var candidateEnd = bucket.AddDays(step - 1);
            var end = candidateEnd < to ? candidateEnd : to;

            long total = 0;
            var any = false;

            foreach (var rows in accounts)
            {
                var last = rows.LastOrDefault(r => r.Date <= end);

                if (last is not null)
                {
                    total += last.Followers!.Value;
                    any = true;
                }
            }

            result.Add(new SeriesPointDto(bucket, any ? (double?)total : null));
        }

        return result;
    }

    // -----------------------------------------------------------------------------------------
    // Plain-language insights
    // -----------------------------------------------------------------------------------------

    private static string Fmt(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private static string Pct(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Short statements comparing the customers with each other.</summary>
    public static List<string> ComparisonInsights(List<CustomerSummary> customers, PeriodDto period)
    {
        var insights = new List<string>();

        if (customers.Count < 2)
        {
            return insights;
        }

        var days = PeriodDays(period);

        var topViews = customers.OrderByDescending(c => c.Total.Views).First();

        if (topViews.Total.Views > 0)
        {
            insights.Add($"{topViews.ClientName} has the most views ({Fmt(topViews.Total.Views)}).");
        }

        var topEngagement = customers
            .Where(c => c.Total.EngagementRate.HasValue)
            .OrderByDescending(c => c.Total.EngagementRate!.Value)
            .FirstOrDefault();

        if (topEngagement is not null)
        {
            insights.Add($"{topEngagement.ClientName} has the highest engagement rate ({Pct(topEngagement.Total.EngagementRate!.Value)}%).");
        }

        var topVirality = customers
            .Where(c => c.Total.ViralityRate.HasValue && c.Total.ViralityRate > 0)
            .OrderByDescending(c => c.Total.ViralityRate!.Value)
            .FirstOrDefault();

        if (topVirality is not null)
        {
            insights.Add($"{topVirality.ClientName}'s content is shared the most ({Pct(topVirality.Total.ViralityRate!.Value)} shares per 100 views).");
        }

        var fastest = customers
            .Where(c => c.Total.ViewsChangePct.HasValue)
            .OrderByDescending(c => c.Total.ViewsChangePct!.Value)
            .FirstOrDefault();

        if (fastest is not null && fastest.Total.ViewsChangePct > 0)
        {
            insights.Add($"{fastest.ClientName} is growing fastest: views are up {Pct(fastest.Total.ViewsChangePct!.Value)}% compared with the previous {days} days.");
        }

        var slowest = customers
            .Where(c => c.Total.ViewsChangePct.HasValue)
            .OrderBy(c => c.Total.ViewsChangePct!.Value)
            .FirstOrDefault();

        if (slowest is not null && slowest.Total.ViewsChangePct < 0 && !ReferenceEquals(slowest, fastest))
        {
            insights.Add($"{slowest.ClientName} needs attention: views are down {Pct(Math.Abs(slowest.Total.ViewsChangePct!.Value))}% compared with the previous {days} days.");
        }

        var followerLeader = customers
            .Where(c => c.Total.FollowersGrowthPct.HasValue)
            .OrderByDescending(c => c.Total.FollowersGrowthPct!.Value)
            .FirstOrDefault();

        if (followerLeader is not null && followerLeader.Total.FollowersGrowthPct > 0)
        {
            insights.Add($"{followerLeader.ClientName} gains followers fastest ({Pct(followerLeader.Total.FollowersGrowthPct!.Value)}% in {days} days, where follower numbers are available).");
        }

        return insights;
    }

    /// <summary>Short statements about one customer: best platform, what is growing, which post type works.</summary>
    public static List<string> DetailInsights(CustomerSummary customer, List<PostTypeSummary> types, PeriodDto period)
    {
        var insights = new List<string>();
        var days = PeriodDays(period);
        var active = customer.Platforms.Where(p => p.Metrics.Views > 0).ToList();

        if (active.Count >= 2)
        {
            var byViews = active.OrderByDescending(p => p.Metrics.Views).First();
            insights.Add($"{byViews.Platform} brings the most views ({Fmt(byViews.Metrics.Views)}).");

            var byEngagement = active
                .Where(p => p.Metrics.EngagementRate.HasValue)
                .OrderByDescending(p => p.Metrics.EngagementRate!.Value)
                .FirstOrDefault();

            if (byEngagement is not null)
            {
                insights.Add($"{byEngagement.Platform} has the best engagement rate ({Pct(byEngagement.Metrics.EngagementRate!.Value)}%).");
            }

            var byVirality = active
                .Where(p => p.Metrics.ViralityRate.HasValue && p.Metrics.ViralityRate > 0)
                .OrderByDescending(p => p.Metrics.ViralityRate!.Value)
                .FirstOrDefault();

            if (byVirality is not null)
            {
                insights.Add($"Content spreads most on {byVirality.Platform} ({Pct(byVirality.Metrics.ViralityRate!.Value)} shares per 100 views).");
            }
        }

        var growing = customer.Platforms
            .Where(p => p.Metrics.ViewsChangePct.HasValue)
            .OrderByDescending(p => p.Metrics.ViewsChangePct!.Value)
            .FirstOrDefault();

        if (growing is not null && growing.Metrics.ViewsChangePct > 0)
        {
            insights.Add($"{growing.Platform} views are up {Pct(growing.Metrics.ViewsChangePct!.Value)}% compared with the previous {days} days.");
        }

        var falling = customer.Platforms
            .Where(p => p.Metrics.ViewsChangePct.HasValue)
            .OrderBy(p => p.Metrics.ViewsChangePct!.Value)
            .FirstOrDefault();

        if (falling is not null && falling.Metrics.ViewsChangePct < 0)
        {
            insights.Add($"{falling.Platform} views are down {Pct(Math.Abs(falling.Metrics.ViewsChangePct!.Value))}% compared with the previous {days} days.");
        }

        if (customer.Total.FollowersGrowth.HasValue && customer.Total.FollowersStart > 0)
        {
            var gained = customer.Total.FollowersGrowth.Value;
            var verb = gained >= 0 ? "gained" : "lost";

            insights.Add($"Followers {verb} {Fmt(Math.Abs(gained))} in {days} days (where follower numbers are available).");
        }

        var rated = types
            .Where(t => t.Posts >= 2 && t.EngagementRate.HasValue && t.EngagementRate > 0)
            .OrderByDescending(t => t.EngagementRate!.Value)
            .ToList();

        if (rated.Count >= 2)
        {
            var best = rated.First();
            var worst = rated.Last();
            var ratio = best.EngagementRate!.Value / worst.EngagementRate!.Value;

            if (ratio >= 1.3)
            {
                insights.Add($"{best.Type} posts get {ratio.ToString("0.#", CultureInfo.InvariantCulture)}x the engagement rate of {worst.Type} posts.");
            }
        }

        return insights;
    }
}
