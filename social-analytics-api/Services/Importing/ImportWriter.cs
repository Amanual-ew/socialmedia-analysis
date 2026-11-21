using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Importing;

/// <summary>
/// Saves parsed rows into the database for one account. Uploading the same file again updates rows
/// instead of creating duplicates.
///
///  - Daily rows: one row per account per day. Only the columns present in the file are written,
///    so an "overview" file and a separate "followers" file can be combined for the same days.
///  - Post rows: posts are matched by their id. Each upload stores one snapshot of the post's totals
///    for the upload day, so growth of a post over time can be tracked by uploading again later.
/// </summary>
public static class ImportWriter
{
    public static Task<WriteSummary> WriteAsync(
        AppDbContext db,
        SocialAccount account,
        ParsedImport parsed,
        DateOnly capturedOn,
        CancellationToken ct = default)
    {
        return parsed.Kind == ImportKind.Daily
            ? WriteDailyAsync(db, account, parsed, ct)
            : WritePostsAsync(db, account, parsed, capturedOn, ct);
    }

    private static async Task<WriteSummary> WriteDailyAsync(
        AppDbContext db,
        SocialAccount account,
        ParsedImport parsed,
        CancellationToken ct)
    {
        // If a date appears twice in the file, the last row wins.
        var rows = parsed.DailyRows
            .GroupBy(r => r.Date)
            .Select(g => g.Last())
            .ToList();

        var minDate = rows.Min(r => r.Date);
        var maxDate = rows.Max(r => r.Date);

        var existing = await db.AccountMetrics
            .Where(m => m.SocialAccountId == account.Id && m.Date >= minDate && m.Date <= maxDate)
            .ToDictionaryAsync(m => m.Date, ct);

        var inserted = 0;
        var updated = 0;
        var columns = parsed.Columns;

        foreach (var row in rows)
        {
            if (!existing.TryGetValue(row.Date, out var metric))
            {
                metric = new AccountMetric { SocialAccountId = account.Id, Date = row.Date };
                db.AccountMetrics.Add(metric);
                inserted++;
            }
            else
            {
                updated++;
            }

            if (columns.HasFlag(DailyColumns.Views)) metric.Views = row.Views ?? 0;
            if (columns.HasFlag(DailyColumns.ProfileViews)) metric.ProfileViews = row.ProfileViews ?? 0;
            if (columns.HasFlag(DailyColumns.Likes)) metric.Likes = row.Likes ?? 0;
            if (columns.HasFlag(DailyColumns.Comments)) metric.Comments = row.Comments ?? 0;
            if (columns.HasFlag(DailyColumns.Shares)) metric.Shares = row.Shares ?? 0;
            if (columns.HasFlag(DailyColumns.Saves)) metric.Saves = row.Saves ?? 0;
            if (columns.HasFlag(DailyColumns.Reach)) metric.Reach = row.Reach;
            if (columns.HasFlag(DailyColumns.Followers)) metric.Followers = row.Followers;
        }

        await db.SaveChangesAsync(ct);

        return new WriteSummary(inserted, updated);
    }

    private static async Task<WriteSummary> WritePostsAsync(
        AppDbContext db,
        SocialAccount account,
        ParsedImport parsed,
        DateOnly capturedOn,
        CancellationToken ct)
    {
        var rows = parsed.PostRows;
        var keys = rows.Select(r => r.ExternalId).ToList();

        var existingPosts = await db.Posts
            .Where(p => p.SocialAccountId == account.Id && p.ExternalId != null && keys.Contains(p.ExternalId))
            .ToListAsync(ct);

        var postsByKey = existingPosts.ToDictionary(p => p.ExternalId!);
        var existingIds = existingPosts.Select(p => p.Id).ToList();

        // Today's snapshots, so a second upload on the same day updates them instead of duplicating them.
        var todaysSnapshots = await db.PostMetrics
            .Where(m => m.CapturedOn == capturedOn && existingIds.Contains(m.PostId))
            .ToDictionaryAsync(m => m.PostId, ct);

        var inserted = 0;
        var updated = 0;

        foreach (var row in rows)
        {
            Post post;
            PostMetric? snapshot = null;

            if (postsByKey.TryGetValue(row.ExternalId, out var existingPost))
            {
                post = existingPost;
                updated++;

                todaysSnapshots.TryGetValue(post.Id, out snapshot);

                post.Type = row.Type;
                post.Caption = row.Caption;
                post.Url = row.Url;
                post.PublishedAt = row.PublishedAt;
            }
            else
            {
                post = new Post
                {
                    SocialAccountId = account.Id,
                    ExternalId = row.ExternalId,
                    Type = row.Type,
                    Caption = row.Caption,
                    Url = row.Url,
                    PublishedAt = row.PublishedAt
                };

                db.Posts.Add(post);
                inserted++;
            }

            if (snapshot is null)
            {
                snapshot = new PostMetric { Post = post, CapturedOn = capturedOn };
                db.PostMetrics.Add(snapshot);
            }

            snapshot.Views = row.Views;
            snapshot.Reach = row.Reach;
            snapshot.Likes = row.Likes;
            snapshot.Comments = row.Comments;
            snapshot.Shares = row.Shares;
            snapshot.Saves = row.Saves;
        }

        await db.SaveChangesAsync(ct);

        return new WriteSummary(inserted, updated);
    }
}
