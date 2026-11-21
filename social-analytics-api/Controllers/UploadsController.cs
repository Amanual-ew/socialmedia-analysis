using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Dtos;
using SocialAnalytics.Api.Extensions;
using SocialAnalytics.Api.Models;
using SocialAnalytics.Api.Services.Importing;

namespace SocialAnalytics.Api.Controllers;

/// <summary>Upload exported CSV files for a customer and platform, and see the upload history.</summary>
[ApiController]
[Authorize]
[Route("api/uploads")]
public class UploadsController : ControllerBase
{
    private const long MaxFileBytes = 5 * 1024 * 1024;

    private readonly AppDbContext _db;

    public UploadsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>The 50 most recent uploads, newest first.</summary>
    [HttpGet]
    public async Task<ActionResult<List<UploadDto>>> GetRecent()
    {
        var userId = User.GetUserId();

        var uploads = await _db.Uploads
            .AsNoTracking()
            .Include(u => u.SocialAccount)
            .ThenInclude(a => a!.Client)
            .Where(u => u.UserId == userId)
            .OrderByDescending(u => u.UploadedAt)
            .Take(50)
            .ToListAsync();

        var result = uploads
            .Select(u => new UploadDto(
                u.Id,
                u.FileName,
                u.Platform,
                u.Status,
                u.RowsImported,
                u.ErrorMessage,
                u.UploadedAt,
                u.SocialAccountId,
                u.SocialAccount?.AccountName,
                u.SocialAccount?.Client.Name))
            .ToList();

        return Ok(result);
    }

    /// <summary>
    /// Uploads one CSV file. Send it as multipart/form-data with the fields clientId, platform, file
    /// and optionally accountName. The account is created automatically if the customer has none on that platform.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UploadResultDto>> Create([FromForm] UploadRequest request)
    {
        var userId = User.GetUserId();

        // The customer must belong to the logged-in user.
        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == request.ClientId && c.UserId == userId);

        if (client is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Client not found",
                Detail = "No customer with this id exists in your account.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var file = request.File;

        if (file.Length == 0)
        {
            return Fail("The file is empty", "The uploaded file has no content.");
        }

        if (file.Length > MaxFileBytes)
        {
            return Fail("The file is too large", "The file must be 5 MB or smaller.");
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return Fail("Unsupported file type", "Only .csv files are supported. In Excel, use Save As and choose CSV.");
        }

        var platform = request.Platform!.Value;
        var fileName = Clip(Path.GetFileName(file.FileName), 260);

        string text;

        using (var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
        {
            text = await reader.ReadToEndAsync();
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Read the file first. If it cannot be understood, nothing is created.
        ParsedImport parsed;

        try
        {
            parsed = ImportParser.Parse(text, platform, today);
        }
        catch (ImportException ex)
        {
            await LogUploadAsync(userId, null, platform, fileName, UploadStatus.Failed, 0, ex.Message);
            return Fail("Could not read the file", ex.Message);
        }

        var resolution = await ResolveAccountAsync(client, platform, request.AccountName);

        if (resolution.Error is not null)
        {
            return resolution.Error;
        }

        var account = resolution.Account!;

        WriteSummary summary;

        try
        {
            summary = await ImportWriter.WriteAsync(_db, account, parsed, today);
        }
        catch (DbUpdateException)
        {
            // Forget the half-saved changes before logging the failure.
            _db.ChangeTracker.Clear();

            await LogUploadAsync(userId, account.Id, platform, fileName, UploadStatus.Failed, 0,
                "The database rejected the data.");

            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Could not save the data",
                Detail = "The database rejected the data from this file.",
                Status = StatusCodes.Status500InternalServerError
            });
        }

        var upload = await LogUploadAsync(userId, account.Id, platform, fileName, UploadStatus.Completed, summary.Total, null);

        return Ok(new UploadResultDto(
            upload.Id,
            account.Id,
            account.AccountName,
            resolution.Created,
            parsed.Kind.ToString(),
            parsed.RowsRead,
            summary.Total,
            parsed.RowsSkipped,
            summary.Inserted,
            summary.Updated,
            parsed.Warnings,
            parsed.IgnoredColumns));
    }

    private sealed record AccountResolution(SocialAccount? Account, bool Created, ActionResult? Error);

    /// <summary>
    /// Finds the account the file belongs to, or creates it.
    ///  - With accountName: that account (created if the customer does not have it on this platform).
    ///  - Without: the customer's only account on the platform, or a new one named like the customer.
    ///    If the customer has several accounts on the platform, the admin must say which one.
    /// </summary>
    private async Task<AccountResolution> ResolveAccountAsync(Client client, Platform platform, string? accountName)
    {
        var accounts = await _db.SocialAccounts
            .Where(a => a.ClientId == client.Id && a.Platform == platform)
            .ToListAsync();

        var name = (accountName ?? string.Empty).Trim().TrimStart('@').Trim();

        if (name.Length > 0)
        {
            var match = accounts.FirstOrDefault(a => string.Equals(a.AccountName, name, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return new AccountResolution(match, false, null);
            }
        }
        else if (accounts.Count == 1)
        {
            return new AccountResolution(accounts[0], false, null);
        }
        else if (accounts.Count > 1)
        {
            var names = string.Join(", ", accounts.Select(a => a.AccountName));

            return new AccountResolution(null, false, Fail(
                "Choose an account",
                $"This customer has several {platform} accounts ({names}). Send accountName to choose one."));
        }
        else
        {
            name = client.Name;
        }

        var account = new SocialAccount
        {
            ClientId = client.Id,
            Platform = platform,
            AccountName = name
        };

        _db.SocialAccounts.Add(account);
        await _db.SaveChangesAsync();

        return new AccountResolution(account, true, null);
    }

    private async Task<Upload> LogUploadAsync(
        int userId,
        int? accountId,
        Platform platform,
        string fileName,
        UploadStatus status,
        int rowsImported,
        string? error)
    {
        var upload = new Upload
        {
            UserId = userId,
            SocialAccountId = accountId,
            Platform = platform,
            FileName = fileName,
            Status = status,
            RowsImported = rowsImported,
            ErrorMessage = error is null ? null : Clip(error, 2000)
        };

        _db.Uploads.Add(upload);
        await _db.SaveChangesAsync();

        return upload;
    }

    private ActionResult Fail(string title, string detail) =>
        BadRequest(new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = StatusCodes.Status400BadRequest
        });

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];
}
