using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Services.Importing;

/// <summary>What kind of file was uploaded.</summary>
public enum ImportKind
{
    /// <summary>One row per day for the whole account (for example the TikTok Overview export).</summary>
    Daily,

    /// <summary>One row per post (for example the Meta Business Suite content export).</summary>
    Posts
}

/// <summary>Which metric columns a daily file contained. Only these are written, so files can be combined.</summary>
[Flags]
public enum DailyColumns
{
    None = 0,
    Views = 1,
    ProfileViews = 2,
    Likes = 4,
    Comments = 8,
    Shares = 16,
    Saves = 32,
    Reach = 64,
    Followers = 128
}

public class DailyRow
{
    public DateOnly Date { get; set; }
    public long? Views { get; set; }
    public long? ProfileViews { get; set; }
    public long? Likes { get; set; }
    public long? Comments { get; set; }
    public long? Shares { get; set; }
    public long? Saves { get; set; }
    public long? Reach { get; set; }
    public long? Followers { get; set; }
}

public class PostRow
{
    /// <summary>The platform's post id, or a stable generated key when the file has none.</summary>
    public string ExternalId { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
    public PostType Type { get; set; } = PostType.Other;
    public string? Caption { get; set; }
    public string? Url { get; set; }
    public long Views { get; set; }
    public long Reach { get; set; }
    public long Likes { get; set; }
    public long Comments { get; set; }
    public long Shares { get; set; }
    public long Saves { get; set; }
}

public class ParsedImport
{
    public ImportKind Kind { get; set; }
    public DailyColumns Columns { get; set; } = DailyColumns.None;
    public List<DailyRow> DailyRows { get; set; } = new();
    public List<PostRow> PostRows { get; set; } = new();
    public int RowsRead { get; set; }
    public int RowsSkipped { get; set; }
    public List<string> Warnings { get; set; } = new();

    /// <summary>Columns in the file that the importer did not use. Helps when a platform changes its export.</summary>
    public List<string> IgnoredColumns { get; set; } = new();
}

/// <summary>Raised when a file cannot be understood. The message is safe to show to the admin.</summary>
public class ImportException : Exception
{
    public ImportException(string message) : base(message)
    {
    }
}

public record WriteSummary(int Inserted, int Updated)
{
    public int Total => Inserted + Updated;
}
