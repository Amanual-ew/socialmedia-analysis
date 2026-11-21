using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Dtos;

/// <summary>The form sent with a CSV upload (multipart/form-data).</summary>
public class UploadRequest
{
    /// <summary>The customer the file belongs to.</summary>
    [Range(1, int.MaxValue)]
    public int ClientId { get; set; }

    /// <summary>"Instagram", "TikTok" or "Facebook".</summary>
    [Required]
    public Platform? Platform { get; set; }

    /// <summary>
    /// Optional. Which account of that customer on that platform the file is for.
    /// If left out, the customer's only account on that platform is used, or one is created automatically.
    /// </summary>
    [StringLength(200)]
    public string? AccountName { get; set; }

    [Required]
    public IFormFile File { get; set; } = null!;
}

public record UploadResultDto(
    int UploadId,
    int AccountId,
    string AccountName,
    bool AccountCreated,
    string Kind,
    int RowsRead,
    int RowsImported,
    int RowsSkipped,
    int Inserted,
    int Updated,
    List<string> Warnings,
    List<string> IgnoredColumns);

public record UploadDto(
    int Id,
    string FileName,
    Platform Platform,
    UploadStatus Status,
    int RowsImported,
    string? ErrorMessage,
    DateTime UploadedAt,
    int? AccountId,
    string? AccountName,
    string? ClientName);
