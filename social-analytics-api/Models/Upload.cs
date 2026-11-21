namespace SocialAnalytics.Api.Models;

/// <summary>Tracks one CSV import so the manager can see what was uploaded and whether it worked.</summary>
public class Upload
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    /// <summary>The account the data was imported into. Null if the account was later deleted.</summary>
    public int? SocialAccountId { get; set; }

    public SocialAccount? SocialAccount { get; set; }

    public Platform Platform { get; set; }

    public string FileName { get; set; } = string.Empty;

    public UploadStatus Status { get; set; } = UploadStatus.Pending;

    public int RowsImported { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
