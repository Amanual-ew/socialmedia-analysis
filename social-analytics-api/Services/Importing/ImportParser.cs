using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Importing;

/// <summary>
/// Turns the text of an exported CSV file into rows ready to save. It works for Facebook, Instagram and TikTok
/// exports by recognising column names, so it still works when a platform renames or reorders columns.
///
/// Two kinds of file are recognised:
///  - Daily files: one row per day for the whole account (a Date column and metric columns, no post columns).
///  - Post files: one row per post (a post id, link, caption or publish time column).
///
/// Header names are compared after removing spaces, punctuation and capital letters,
/// so "Video Views", "video_views" and "VIDEO VIEWS" are all the same.
/// </summary>
public static class ImportParser
{
    private const int MaxRows = 50_000;
    private const int MaxWarnings = 15;
    private const int MaxCaptionLength = 2000;
    private const int MaxUrlLength = 2048;

    // Column name aliases, in priority order. Names are normalized: lowercase letters and digits only.
    private static readonly string[] DateAliases = { "date", "day" };
    private static readonly string[] PostIdAliases = { "postid", "videoid", "id" };
    private static readonly string[] LinkAliases = { "permalink", "videolink", "postlink", "link", "url", "posturl" };
    private static readonly string[] CaptionAliases = { "description", "caption", "videotitle", "posttitle", "title", "message" };
    private static readonly string[] PublishedAliases = { "publishtime", "publishdate", "publishedat", "published", "posttime", "postdate", "createtime", "createdat" };
    private static readonly string[] TypeAliases = { "posttype", "mediatype", "contenttype", "type" };

    private static readonly string[] ViewsAliases = { "views", "videoviews", "totalviews", "plays", "playcount", "impressions" };
    private static readonly string[] ProfileViewsAliases = { "profileviews", "profilevisits", "pagevisits", "pageviews" };
    private static readonly string[] LikesAliases = { "likes", "totallikes", "reactions", "totalreactions" };
    private static readonly string[] CommentsAliases = { "comments", "totalcomments" };
    private static readonly string[] SharesAliases = { "shares", "totalshares", "reposts" };
    private static readonly string[] SavesAliases = { "saves", "totalsaves", "bookmarks", "totalbookmarks" };
    private static readonly string[] ReachAliases = { "reach", "accountsreached", "uniqueviewers" };
    private static readonly string[] FollowersAliases = { "followers", "totalfollowers", "followercount" };

    private sealed class Cols
    {
        public int Date { get; init; }
        public int PostId { get; init; }
        public int Link { get; init; }
        public int Caption { get; init; }
        public int Published { get; init; }
        public int Type { get; init; }
        public int Views { get; init; }
        public int ProfileViews { get; init; }
        public int Likes { get; init; }
        public int Comments { get; init; }
        public int Shares { get; init; }
        public int Saves { get; init; }
        public int Reach { get; init; }
        public int Followers { get; init; }
    }

    /// <summary>Reads the file text. Throws <see cref="ImportException"/> with a clear message if it cannot be used.</summary>
    public static ParsedImport Parse(string csvText, Platform platform, DateOnly today)
    {
        var rows = SimpleCsvReader.Read(csvText);

        if (rows.Count < 2)
        {
            throw new ImportException("The file has no data rows. It needs a header row and at least one row of data.");
        }

        if (rows.Count - 1 > MaxRows)
        {
            throw new ImportException($"The file has more than {MaxRows:N0} rows, which is too many for one upload.");
        }

        var rawHeaders = rows[0].Select(h => h.Trim()).ToArray();
        var headers = rawHeaders.Select(Normalize).ToArray();
        var cols = Locate(headers);

        var isPostFile = cols.PostId >= 0 || cols.Link >= 0 || cols.Caption >= 0 || cols.Published >= 0;

        return isPostFile
            ? ParsePosts(rows, rawHeaders, cols, platform, today)
            : ParseDaily(rows, rawHeaders, cols, today);
    }

    /// <summary>Lowercase letters and digits only: "Video Views" becomes "videoviews".</summary>
    public static string Normalize(string header)
    {
        var sb = new StringBuilder(header.Length);

        foreach (var ch in header)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }

    private static Cols Locate(string[] headers) => new()
    {
        Date = FindColumn(headers, DateAliases),
        PostId = FindColumn(headers, PostIdAliases),
        Link = FindColumn(headers, LinkAliases),
        Caption = FindColumn(headers, CaptionAliases),
        Published = FindColumn(headers, PublishedAliases),
        Type = FindColumn(headers, TypeAliases),
        Views = FindColumn(headers, ViewsAliases),
        ProfileViews = FindColumn(headers, ProfileViewsAliases),
        Likes = FindColumn(headers, LikesAliases),
        Comments = FindColumn(headers, CommentsAliases),
        Shares = FindColumn(headers, SharesAliases),
        Saves = FindColumn(headers, SavesAliases),
        Reach = FindColumn(headers, ReachAliases),
        Followers = FindColumn(headers, FollowersAliases)
    };

    /// <summary>Returns the index of the first alias (in priority order) that matches a header, or -1.</summary>
    private static int FindColumn(string[] headers, string[] aliases)
    {
        foreach (var alias in aliases)
        {
            var index = Array.IndexOf(headers, alias);

            if (index >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static ParsedImport ParseDaily(List<string[]> rows, string[] rawHeaders, Cols c, DateOnly today)
    {
        if (c.Date < 0)
        {
            throw new ImportException(
                "I could not find a date column (looked for: Date, Day). " + FoundColumns(rawHeaders));
        }

        var columns = DailyColumns.None;
        if (c.Views >= 0) columns |= DailyColumns.Views;
        if (c.ProfileViews >= 0) columns |= DailyColumns.ProfileViews;
        if (c.Likes >= 0) columns |= DailyColumns.Likes;
        if (c.Comments >= 0) columns |= DailyColumns.Comments;
        if (c.Shares >= 0) columns |= DailyColumns.Shares;
        if (c.Saves >= 0) columns |= DailyColumns.Saves;
        if (c.Reach >= 0) columns |= DailyColumns.Reach;
        if (c.Followers >= 0) columns |= DailyColumns.Followers;

        if (columns == DailyColumns.None)
        {
            throw new ImportException(
                "I found a date column but no metric columns (looked for: Views, Profile Views, Likes, Comments, " +
                "Shares, Saves, Reach, Followers). " + FoundColumns(rawHeaders));
        }

        var result = new ParsedImport { Kind = ImportKind.Daily, Columns = columns };

        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            result.RowsRead++;

            var dateText = Cell(row, c.Date);

            if (!DateParsing.TryParse(dateText, today, out var date, out _))
            {
                Skip(result, i + 1, $"could not read the date \"{dateText}\"");
                continue;
            }

            result.DailyRows.Add(new DailyRow
            {
                Date = date,
                Views = Number(row, c.Views),
                ProfileViews = Number(row, c.ProfileViews),
                Likes = Number(row, c.Likes),
                Comments = Number(row, c.Comments),
                Shares = Number(row, c.Shares),
                Saves = Number(row, c.Saves),
                Reach = Number(row, c.Reach),
                Followers = Number(row, c.Followers)
            });
        }

        if (result.DailyRows.Count == 0)
        {
            throw NoUsableRows(result);
        }

        var used = new HashSet<int>();
        AddUsed(used, c.Date, c.Views, c.ProfileViews, c.Likes, c.Comments, c.Shares, c.Saves, c.Reach, c.Followers);
        result.IgnoredColumns = Ignored(rawHeaders, used);

        return result;
    }

    private static ParsedImport ParsePosts(List<string[]> rows, string[] rawHeaders, Cols c, Platform platform, DateOnly today)
    {
        // Prefer the publish time; fall back to a plain Date column.
        var dateIndex = c.Published >= 0 ? c.Published : c.Date;

        if (dateIndex < 0)
        {
            throw new ImportException(
                "This looks like a posts file, but I could not find the publish date " +
                "(looked for: Publish time, Post time, Create time, Date). " + FoundColumns(rawHeaders));
        }

        if (c.Views < 0 && c.Reach < 0 && c.Likes < 0 && c.Comments < 0 && c.Shares < 0 && c.Saves < 0)
        {
            throw new ImportException(
                "This looks like a posts file, but I found no metric columns (looked for: Views, Reach, Likes or " +
                "Reactions, Comments, Shares, Saves). " + FoundColumns(rawHeaders));
        }

        var result = new ParsedImport { Kind = ImportKind.Posts };
        var byKey = new Dictionary<string, PostRow>();

        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            result.RowsRead++;

            var dateText = Cell(row, dateIndex);

            if (!DateParsing.TryParse(dateText, today, out var date, out var time))
            {
                Skip(result, i + 1, $"could not read the publish date \"{dateText}\"");
                continue;
            }

            var publishedAt = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Utc);
            var caption = Clip(Cell(row, c.Caption), MaxCaptionLength);
            var link = Clip(Cell(row, c.Link), MaxUrlLength);
            var key = BuildKey(Cell(row, c.PostId), link, publishedAt, caption);

            // If the same post appears twice in one file, the last row wins.
            byKey[key] = new PostRow
            {
                ExternalId = key,
                PublishedAt = publishedAt,
                Type = MapType(Cell(row, c.Type), platform),
                Caption = caption,
                Url = link,
                Views = Number(row, c.Views) ?? 0,
                Reach = Number(row, c.Reach) ?? 0,
                Likes = Number(row, c.Likes) ?? 0,
                Comments = Number(row, c.Comments) ?? 0,
                Shares = Number(row, c.Shares) ?? 0,
                Saves = Number(row, c.Saves) ?? 0
            };
        }

        result.PostRows = byKey.Values.ToList();

        if (result.PostRows.Count == 0)
        {
            throw NoUsableRows(result);
        }

        var used = new HashSet<int>();
        AddUsed(used, dateIndex, c.PostId, c.Link, c.Caption, c.Type, c.Views, c.Reach, c.Likes, c.Comments, c.Shares, c.Saves);
        result.IgnoredColumns = Ignored(rawHeaders, used);

        return result;
    }

    /// <summary>
    /// A stable id for a post so that uploading the same file again updates posts instead of duplicating them.
    /// Uses the file's post id or link when there is one that fits, otherwise a hash.
    /// </summary>
    private static string BuildKey(string postId, string? link, DateTime publishedAt, string? caption)
    {
        string? raw = null;

        if (!string.IsNullOrWhiteSpace(postId))
        {
            raw = postId.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(link))
        {
            raw = link;
        }

        if (raw is not null && raw.Length <= 100)
        {
            return raw;
        }

        var source = raw ?? $"{publishedAt:O}|{caption}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));

        return "gen-" + hash[..32];
    }

    private static PostType MapType(string text, Platform platform)
    {
        var t = text.ToLowerInvariant();

        if (t.Contains("reel")) return PostType.Reel;
        if (t.Contains("story")) return PostType.Story;
        if (t.Contains("carousel") || t.Contains("album") || t.Contains("multi")) return PostType.Carousel;
        if (t.Contains("video")) return PostType.Video;
        if (t.Contains("photo") || t.Contains("image") || t.Contains("picture")) return PostType.Image;
        if (t.Contains("text") || t.Contains("status")) return PostType.Text;

        // TikTok posts are always videos, even when the file has no type column.
        if (t.Length == 0 && platform == Platform.TikTok) return PostType.Video;

        return PostType.Other;
    }

    private static string Cell(string[] row, int index) =>
        index >= 0 && index < row.Length ? row[index].Trim() : string.Empty;

    private static long? Number(string[] row, int index) =>
        index < 0 ? null : ParseNumber(Cell(row, index));

    /// <summary>Reads "1,234", "1234", "12.0" and similar. Empty, "-" and percentages give null. Negatives become 0.</summary>
    private static long? ParseNumber(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var s = text.Trim().Replace(",", "").Replace(" ", "");

        if (s == "-" || s == "—" || s.EndsWith('%'))
        {
            return null;
        }

        if (long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole))
        {
            return whole < 0 ? 0 : whole;
        }

        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            && !double.IsNaN(number)
            && !double.IsInfinity(number))
        {
            return number < 0 ? 0 : (long)Math.Round(number);
        }

        return null;
    }

    private static string? Clip(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= max ? value : value[..max];
    }

    private static void Skip(ParsedImport result, int line, string reason)
    {
        result.RowsSkipped++;

        if (result.Warnings.Count < MaxWarnings)
        {
            result.Warnings.Add($"Row {line}: {reason}.");
        }
    }

    private static ImportException NoUsableRows(ParsedImport result)
    {
        var hint = result.Warnings.Count > 0 ? " " + result.Warnings[0] : string.Empty;
        return new ImportException("No usable rows were found in the file." + hint);
    }

    private static void AddUsed(HashSet<int> used, params int[] indexes)
    {
        foreach (var index in indexes)
        {
            if (index >= 0)
            {
                used.Add(index);
            }
        }
    }

    private static List<string> Ignored(string[] rawHeaders, HashSet<int> used) =>
        rawHeaders
            .Select((header, index) => (header, index))
            .Where(x => x.header.Length > 0 && !used.Contains(x.index))
            .Select(x => x.header)
            .ToList();

    private static string FoundColumns(string[] rawHeaders)
    {
        var shown = rawHeaders.Where(h => h.Length > 0).Take(30);
        return "Columns found: " + string.Join(", ", shown) + ".";
    }
}
