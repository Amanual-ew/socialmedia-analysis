using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Dtos;
using SocialAnalytics.Api.Extensions;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Controllers;

/// <summary>
/// Clients are the brands a manager works for. Every query is limited to the logged-in manager's own clients.
/// </summary>
[ApiController]
[Authorize]
[Route("api/clients")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClientsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lists the manager's clients with the number of accounts each has.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ClientDto>>> GetAll()
    {
        var userId = User.GetUserId();

        var clients = await _db.Clients
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Name)
            .Select(c => new ClientDto(c.Id, c.Name, c.Industry, c.CreatedAt, c.Accounts.Count))
            .ToListAsync();

        return Ok(clients);
    }

    /// <summary>Returns one client with all its social accounts.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientDetailDto>> Get(int id)
    {
        var userId = User.GetUserId();

        var client = await _db.Clients
            .AsNoTracking()
            .Include(c => c.Accounts)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (client is null)
        {
            return NotFound();
        }

        return Ok(ToDetailDto(client));
    }

    /// <summary>Creates a client for the logged-in manager.</summary>
    [HttpPost]
    public async Task<ActionResult<ClientDto>> Create(ClientRequest request)
    {
        var userId = User.GetUserId();
        var name = request.Name.Trim();
        var nameLower = name.ToLowerInvariant();

        var exists = await _db.Clients
            .AnyAsync(c => c.UserId == userId && c.Name.ToLower() == nameLower);

        if (exists)
        {
            return DuplicateName();
        }

        var client = new Client
        {
            UserId = userId,
            Name = name,
            Industry = CleanOptional(request.Industry)
        };

        _db.Clients.Add(client);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Unique index caught a duplicate created at the same moment.
            return DuplicateName();
        }

        return CreatedAtAction(nameof(Get), new { id = client.Id }, ToDto(client, 0));
    }

    /// <summary>Renames a client or changes its industry.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClientDto>> Update(int id, ClientRequest request)
    {
        var userId = User.GetUserId();

        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (client is null)
        {
            return NotFound();
        }

        var name = request.Name.Trim();
        var nameLower = name.ToLowerInvariant();

        var duplicate = await _db.Clients
            .AnyAsync(c => c.UserId == userId && c.Id != id && c.Name.ToLower() == nameLower);

        if (duplicate)
        {
            return DuplicateName();
        }

        client.Name = name;
        client.Industry = CleanOptional(request.Industry);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return DuplicateName();
        }

        var accountCount = await _db.SocialAccounts.CountAsync(a => a.ClientId == id);

        return Ok(ToDto(client, accountCount));
    }

    /// <summary>
    /// Deletes a client. This also deletes all of its accounts and their posts and metrics (cascade).
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.GetUserId();

        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (client is null)
        {
            return NotFound();
        }

        _db.Clients.Remove(client);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static ClientDto ToDto(Client client, int accountCount) =>
        new(client.Id, client.Name, client.Industry, client.CreatedAt, accountCount);

    private static ClientDetailDto ToDetailDto(Client client) =>
        new(
            client.Id,
            client.Name,
            client.Industry,
            client.CreatedAt,
            client.Accounts
                .OrderBy(a => a.Platform)
                .ThenBy(a => a.AccountName)
                .Select(a => new AccountDto(a.Id, a.ClientId, client.Name, a.Platform, a.AccountName, a.CreatedAt))
                .ToList());

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private ActionResult DuplicateName() =>
        Conflict(new ProblemDetails
        {
            Title = "Client already exists",
            Detail = "You already have a client with this name.",
            Status = StatusCodes.Status409Conflict
        });
}
