using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Extensions;
using SocialAnalytics.Api.Models;
using SocialAnalytics.Api.Services.Analytics;

namespace SocialAnalytics.Api.Controllers;

public record PostRowDto(
    int PostId,
    int ClientId,
    string ClientName,
    Platform Platform,
    PostType Type,
    string? Caption,
    string? Url,
    DateTime PublishedAt,
    long Views,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    long Interactions,
    double? EngagementRate,
    double? ViralityRate);

public record PostsResultDto(PeriodDto Period, int Total, List<PostRowDto> Posts);

/// <summary>
/// The list of posts behind the numbers, for the post explorer in the dashboard.
/// Only accounts that were uploaded as post files have posts. Newest first.
/// </summary>
[ApiController]
[Authorize]
[Route("api/analytics/posts")]
public class AnalyticsPostsController : ControllerBase
{
    private const int MaxDays = 366;
    private const int MaxTake = 500;

    private readonly AppDbContext _db;

    public AnalyticsPostsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Posts published between from and to (default: the last 30 days), newest first.
    /// Optional filters: clientId, platform (Facebook, Instagram, TikTok), type (Image, Video, Reel, Story, Carousel, Text, Other).
    /// take: how many to return (default 200, at most 500). "total" is how many matched before the limit.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PostsResultDto>> Get(
        [FromQuery] int? clientId = null,
        [FromQuery] Platform? platform = null,
        [FromQuery] PostType? type = null,
        [FromQuery(Name = "from")] DateOnly? fromDate = null,
        [FromQuery(Name = "to")] DateOnly? toDate = null,
        [FromQuery] int take = 200)
    {
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = fromDate ?? end.AddDays(-29);

        if (start > end)
        {
            return Fail("Invalid dates", "from must be on or before to.");
        }

        if (end.DayNumber - start.DayNumber + 1 > MaxDays)
        {
            return Fail("Date range too long", $"Choose a range of at most {MaxDays} days.");
        }

        take = Math.Clamp(take, 1, MaxTake);

        var period = AnalyticsCalculator.MakePeriod(start, end);

        var ids = clientId.HasValue ? new[] { clientId.Value } : null;

        var data = await AnalyticsData.LoadAsync(_db, User.GetUserId(), period.From, period.To, ids, platform);

        var accounts = data.Accounts.ToDictionary(a => a.AccountId);

        var matching = data.Posts
            .Where(p => !type.HasValue || p.Type == type.Value)
            .OrderByDescending(p => p.PublishedAt)
            .ToList();

        var rows = matching
            .Take(take)
            .Select(p =>
            {
                var account = accounts[p.AccountId];
                var interactions = p.Likes + p.Comments + p.Shares + p.Saves;

                return new PostRowDto(
                    p.PostId,
                    account.ClientId,
                    account.ClientName,
                    account.Platform,
                    p.Type,
                    p.Caption,
                    p.Url,
                    p.PublishedAt,
                    p.Views,
                    p.Likes,
                    p.Comments,
                    p.Shares,
                    p.Saves,
                    interactions,
                    AnalyticsCalculator.Rate(interactions, p.Views),
                    AnalyticsCalculator.Rate(p.Shares, p.Views));
            })
            .ToList();

        return Ok(new PostsResultDto(period, matching.Count, rows));
    }

    private ActionResult Fail(string title, string detail) =>
        BadRequest(new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = StatusCodes.Status400BadRequest
        });
}
