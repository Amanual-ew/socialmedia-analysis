using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Extensions;
using SocialAnalytics.Api.Models;
using SocialAnalytics.Api.Services.Analytics;

namespace SocialAnalytics.Api.Controllers;

/// <summary>
/// Read-only analysis of the uploaded data: customers compared with each other, one customer in detail,
/// and time series for charts. All endpoints need a token and only see the logged-in user's data.
/// Dates are written yyyy-MM-dd. Without from/to the last 30 days (up to today, UTC) are used.
/// </summary>
[ApiController]
[Authorize]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private const int MaxDays = 366;

    private readonly AppDbContext _db;

    public AnalyticsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Compares all customers: views, interactions, engagement rate, virality, growth and followers,
    /// with a breakdown per platform, ranks and plain-language insights.
    /// </summary>
    [HttpGet("customers")]
    public async Task<ActionResult<CustomersComparisonDto>> CompareCustomers(
        [FromQuery(Name = "from")] DateOnly? fromDate,
        [FromQuery(Name = "to")] DateOnly? toDate)
    {
        if (!TryResolvePeriod(fromDate, toDate, out var period, out var error))
        {
            return error!;
        }

        var data = await AnalyticsData.LoadAsync(_db, User.GetUserId(), period.PreviousFrom, period.To);

        var customers = AnalyticsCalculator.BuildCustomers(data, period);
        var insights = AnalyticsCalculator.ComparisonInsights(customers, period);

        return Ok(new CustomersComparisonDto(period, customers, insights));
    }

    /// <summary>
    /// One customer in detail: totals, each platform, the best posts, which kinds of post work best,
    /// and plain-language insights.
    /// </summary>
    [HttpGet("customers/{clientId:int}")]
    public async Task<ActionResult<CustomerDetailDto>> CustomerDetail(
        int clientId,
        [FromQuery(Name = "from")] DateOnly? fromDate,
        [FromQuery(Name = "to")] DateOnly? toDate)
    {
        if (!TryResolvePeriod(fromDate, toDate, out var period, out var error))
        {
            return error!;
        }

        var userId = User.GetUserId();

        var client = await _db.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clientId && c.UserId == userId);

        if (client is null)
        {
            return NotFound();
        }

        var data = await AnalyticsData.LoadAsync(_db, userId, period.PreviousFrom, period.To, new[] { clientId });

        var summary = AnalyticsCalculator.BuildCustomers(data, period).FirstOrDefault();

        var total = summary?.Total ?? AnalyticsCalculator.EmptySummary(period);
        var platforms = summary?.Platforms ?? new List<PlatformSummary>();

        var topPosts = AnalyticsCalculator.TopPosts(data, period, 5);
        var postTypes = AnalyticsCalculator.PostTypes(data, period);

        var insights = summary is null
            ? new List<string>()
            : AnalyticsCalculator.DetailInsights(summary, postTypes, period);

        return Ok(new CustomerDetailDto(period, client.Id, client.Name, total, platforms, topPosts, postTypes, insights));
    }

    /// <summary>
    /// A value per day or per week for each customer, for line charts.
    /// metric: views, likes, comments, shares, saves, interactions, engagementRate, viralityRate or followers.
    /// granularity: day or week (weeks start on Monday). Default: day for up to 35 days, otherwise week.
    /// platform: Facebook, Instagram or TikTok (default: all platforms added together).
    /// clientIds: customer ids separated by commas, for example 1,2,3 (default: all customers).
    /// Posts count on their publish day. Rates are recalculated from the summed counts, never averaged.
    /// </summary>
    [HttpGet("series")]
    public async Task<ActionResult<SeriesDto>> Series(
        [FromQuery] string metric = "views",
        [FromQuery] string? granularity = null,
        [FromQuery] Platform? platform = null,
        [FromQuery] string? clientIds = null,
        [FromQuery(Name = "from")] DateOnly? fromDate = null,
        [FromQuery(Name = "to")] DateOnly? toDate = null)
    {
        var metricName = AnalyticsCalculator.SeriesMetrics
            .FirstOrDefault(m => string.Equals(m, metric, StringComparison.OrdinalIgnoreCase));

        if (metricName is null)
        {
            return Fail("Unknown metric", $"metric must be one of: {string.Join(", ", AnalyticsCalculator.SeriesMetrics)}.");
        }

        if (!TryResolvePeriod(fromDate, toDate, out var period, out var error))
        {
            return error!;
        }

        var days = AnalyticsCalculator.PeriodDays(period);
        var grain = (granularity ?? (days <= 35 ? "day" : "week")).Trim().ToLowerInvariant();

        if (grain != "day" && grain != "week")
        {
            return Fail("Unknown granularity", "granularity must be day or week.");
        }

        var weekly = grain == "week";

        if (!TryParseIds(clientIds, out var ids))
        {
            return Fail("Invalid clientIds", "clientIds must be whole numbers separated by commas, for example 1,2,3.");
        }

        var data = await AnalyticsData.LoadAsync(_db, User.GetUserId(), period.PreviousFrom, period.To, ids, platform);

        var points = AnalyticsCalculator.BuildActivity(data);
        var series = new List<CustomerSeriesDto>();

        foreach (var group in data.Accounts.GroupBy(a => a.ClientId))
        {
            var first = group.First();
            var accountIds = group.Select(a => a.AccountId).ToHashSet();

            List<SeriesPointDto> customerPoints;

            if (metricName == "followers")
            {
                var rowsPerAccount = group
                    .Select(a => (IReadOnlyList<DailyFact>)data.Daily.Where(d => d.AccountId == a.AccountId).ToList())
                    .ToList();

                customerPoints = AnalyticsCalculator.BuildFollowerSeries(weekly, period.From, period.To, rowsPerAccount);
            }
            else
            {
                var activity = points.Where(p => accountIds.Contains(p.AccountId)).ToList();
                customerPoints = AnalyticsCalculator.BuildSeries(metricName, weekly, period.From, period.To, activity);
            }

            series.Add(new CustomerSeriesDto(first.ClientId, first.ClientName, customerPoints));
        }

        return Ok(new SeriesDto(metricName, grain, platform, period, series));
    }

    /// <summary>Applies the defaults (last 30 days up to today) and checks the dates.</summary>
    private bool TryResolvePeriod(DateOnly? fromDate, DateOnly? toDate, out PeriodDto period, out ActionResult? error)
    {
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = fromDate ?? end.AddDays(-29);

        if (start > end)
        {
            period = null!;
            error = Fail("Invalid dates", "from must be on or before to.");
            return false;
        }

        if (end.DayNumber - start.DayNumber + 1 > MaxDays)
        {
            period = null!;
            error = Fail("Date range too long", $"Choose a range of at most {MaxDays} days.");
            return false;
        }

        period = AnalyticsCalculator.MakePeriod(start, end);
        error = null;
        return true;
    }

    private static bool TryParseIds(string? text, out List<int>? ids)
    {
        ids = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var result = new List<int>();

        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(part, out var id))
            {
                return false;
            }

            result.Add(id);
        }

        ids = result;
        return true;
    }

    private ActionResult Fail(string title, string detail) =>
        BadRequest(new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = StatusCodes.Status400BadRequest
        });
}
