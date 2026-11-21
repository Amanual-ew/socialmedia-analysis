using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Analytics;

// ---------------------------------------------------------------------------------------------
// Facts loaded from the database (internal)
// ---------------------------------------------------------------------------------------------

public record AccountInfo(int AccountId, int ClientId, string ClientName, Platform Platform, string AccountName);

/// <summary>One day of account-level numbers (for example from the TikTok Overview export).</summary>
public record DailyFact(
    int AccountId,
    DateOnly Date,
    long Views,
    long ProfileViews,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    long? Followers);

/// <summary>One post with its latest known totals.</summary>
public record PostFact(
    int PostId,
    int AccountId,
    DateTime PublishedAt,
    PostType Type,
    string? Caption,
    string? Url,
    long Views,
    long Likes,
    long Comments,
    long Shares,
    long Saves);

/// <summary>
/// One row of activity on a day. Accounts with daily files give one row per day; accounts with post files give
/// one row per post on its publish day ("what the content published that day achieved").
/// </summary>
public record ActivityPoint(
    int AccountId,
    DateOnly Date,
    long Views,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    int Posts);

// ---------------------------------------------------------------------------------------------
// Results sent to the React app
// ---------------------------------------------------------------------------------------------

/// <summary>The period asked for and the period of the same length right before it (used for "change" numbers).</summary>
public record PeriodDto(DateOnly From, DateOnly To, DateOnly PreviousFrom, DateOnly PreviousTo);

/// <summary>
/// Totals for a period. Rates are percentages and are null when there are no views.
/// EngagementRate = (likes + comments + shares + saves) / views. ViralityRate = shares / views.
/// ViewsChangePct compares with the previous period. Follower numbers exist only when the files contained followers.
/// </summary>
public record MetricsSummary(
    long Views,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    long Interactions,
    int Posts,
    double? EngagementRate,
    double? ViralityRate,
    double? ViewsChangePct,
    long? FollowersStart,
    long? FollowersEnd,
    long? FollowersGrowth,
    double? FollowersGrowthPct);

/// <summary>One platform of one customer. Source is "daily" (account-level daily file) or "posts" (post file).</summary>
public record PlatformSummary(
    Platform Platform,
    int AccountId,
    string AccountName,
    string Source,
    MetricsSummary Metrics);

public record CustomerSummary(
    int ClientId,
    string ClientName,
    MetricsSummary Total,
    List<PlatformSummary> Platforms,
    int RankByViews,
    int? RankByEngagement);

public record CustomersComparisonDto(PeriodDto Period, List<CustomerSummary> Customers, List<string> Insights);

public record PostSummaryDto(
    int PostId,
    Platform Platform,
    PostType Type,
    string? Caption,
    string? Url,
    DateTime PublishedAt,
    long Views,
    long Interactions,
    double? EngagementRate,
    double? ViralityRate);

public record PostTypeSummary(
    PostType Type,
    int Posts,
    long Views,
    double AvgViews,
    double? EngagementRate);

public record CustomerDetailDto(
    PeriodDto Period,
    int ClientId,
    string ClientName,
    MetricsSummary Total,
    List<PlatformSummary> Platforms,
    List<PostSummaryDto> TopPosts,
    List<PostTypeSummary> PostTypes,
    List<string> Insights);

public record SeriesPointDto(DateOnly Date, double? Value);

public record CustomerSeriesDto(int ClientId, string ClientName, List<SeriesPointDto> Points);

public record SeriesDto(
    string Metric,
    string Granularity,
    Platform? Platform,
    PeriodDto Period,
    List<CustomerSeriesDto> Series);
