using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Dtos;
using SocialAnalytics.Api.Extensions;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Controllers;

/// <summary>
/// Social accounts (an Instagram, TikTok or Facebook account) that belong to one of the manager's clients.
/// Every query is limited to accounts of the logged-in manager.
/// </summary>
[ApiController]
[Authorize]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AccountsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lists all of the manager's accounts. Use ?clientId=3 to see only one client's accounts.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AccountDto>>> GetAll([FromQuery] int? clientId)
    {
        var userId = User.GetUserId();

        var query = _db.SocialAccounts
            .AsNoTracking()
            .Include(a => a.Client)
            .Where(a => a.Client.UserId == userId);

        if (clientId.HasValue)
        {
            var id = clientId.Value;
            query = query.Where(a => a.ClientId == id);
        }

        var accounts = await query
            .OrderBy(a => a.Client.Name)
            .ThenBy(a => a.Platform)
            .ThenBy(a => a.AccountName)
            .ToListAsync();

        return Ok(accounts.Select(ToDto).ToList());
    }

    /// <summary>Returns one account.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountDto>> Get(int id)
    {
        var userId = User.GetUserId();

        var account = await _db.SocialAccounts
            .AsNoTracking()
            .Include(a => a.Client)
            .FirstOrDefaultAsync(a => a.Id == id && a.Client.UserId == userId);

        if (account is null)
        {
            return NotFound();
        }

        return Ok(ToDto(account));
    }

    /// <summary>Adds an account to one of the manager's clients.</summary>
    [HttpPost]
    public async Task<ActionResult<AccountDto>> Create(CreateAccountRequest request)
    {
        var userId = User.GetUserId();

        // The client must belong to the logged-in manager. A client of someone else looks like "not found".
        var client = await _db.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId && c.UserId == userId);

        if (client is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Client not found",
                Detail = "No client with this id exists in your account.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var accountName = CleanAccountName(request.AccountName);

        if (accountName.Length == 0)
        {
            return EmptyName();
        }

        var platform = request.Platform!.Value;
        var nameLower = accountName.ToLowerInvariant();

        var exists = await _db.SocialAccounts.AnyAsync(a =>
            a.ClientId == client.Id &&
            a.Platform == platform &&
            a.AccountName.ToLower() == nameLower);

        if (exists)
        {
            return DuplicateAccount();
        }

        var account = new SocialAccount
        {
            ClientId = client.Id,
            Platform = platform,
            AccountName = accountName
        };

        _db.SocialAccounts.Add(account);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return DuplicateAccount();
        }

        account.Client = client;

        return CreatedAtAction(nameof(Get), new { id = account.Id }, ToDto(account));
    }

    /// <summary>Changes the account name (handle). The platform and client cannot be changed.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<AccountDto>> Update(int id, UpdateAccountRequest request)
    {
        var userId = User.GetUserId();

        var account = await _db.SocialAccounts
            .Include(a => a.Client)
            .FirstOrDefaultAsync(a => a.Id == id && a.Client.UserId == userId);

        if (account is null)
        {
            return NotFound();
        }

        var accountName = CleanAccountName(request.AccountName);

        if (accountName.Length == 0)
        {
            return EmptyName();
        }

        var nameLower = accountName.ToLowerInvariant();
        var clientId = account.ClientId;
        var platform = account.Platform;

        var duplicate = await _db.SocialAccounts.AnyAsync(a =>
            a.Id != id &&
            a.ClientId == clientId &&
            a.Platform == platform &&
            a.AccountName.ToLower() == nameLower);

        if (duplicate)
        {
            return DuplicateAccount();
        }

        account.AccountName = accountName;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return DuplicateAccount();
        }

        return Ok(ToDto(account));
    }

    /// <summary>
    /// Deletes an account. This also deletes all of its posts and metrics (cascade).
    /// Past CSV uploads stay in the upload log, but no longer point to an account.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.GetUserId();

        var account = await _db.SocialAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.Client.UserId == userId);

        if (account is null)
        {
            return NotFound();
        }

        _db.SocialAccounts.Remove(account);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static AccountDto ToDto(SocialAccount account) =>
        new(account.Id, account.ClientId, account.Client.Name, account.Platform, account.AccountName, account.CreatedAt);

    /// <summary>Trims spaces and a leading @, so "@cafe_addis" and "cafe_addis" are the same account.</summary>
    private static string CleanAccountName(string value) => value.Trim().TrimStart('@').Trim();

    private ActionResult EmptyName() =>
        BadRequest(new ProblemDetails
        {
            Title = "Invalid account name",
            Detail = "The account name cannot be empty.",
            Status = StatusCodes.Status400BadRequest
        });

    private ActionResult DuplicateAccount() =>
        Conflict(new ProblemDetails
        {
            Title = "Account already exists",
            Detail = "This client already has an account with this name on this platform.",
            Status = StatusCodes.Status409Conflict
        });
}
