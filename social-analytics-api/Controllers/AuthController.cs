using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Data;
using SocialAnalytics.Api.Dtos;
using SocialAnalytics.Api.Models;
using SocialAnalytics.Api.Services;

namespace SocialAnalytics.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;

    public AuthController(AppDbContext db, IPasswordHasher<User> hasher, ITokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    /// <summary>
    /// Says whether an account can still be created. True only before the first account exists.
    /// The React app uses this to show either the "create your account" screen or the login screen.
    /// </summary>
    [HttpGet("registration-status")]
    public async Task<ActionResult<RegistrationStatusDto>> RegistrationStatus()
    {
        var hasUsers = await _db.Users.AnyAsync();
        return Ok(new RegistrationStatusDto(!hasUsers));
    }

    /// <summary>
    /// Creates the owner account and logs them in. This system has a single user, so it only works
    /// while no account exists. After the first account is created, registration is closed.
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (await _db.Users.AnyAsync())
        {
            return RegistrationClosed();
        }

        var email = NormalizeEmail(request.Email);

        // The first (and only) account is the Admin.
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Role = UserRole.Admin
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two registrations at the same moment with the same email: the unique index stops the second one.
            return RegistrationClosed();
        }

        return StatusCode(StatusCodes.Status201Created, BuildResponse(user));
    }

    /// <summary>Checks the email and password and returns a JWT.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Same message for "no such email" and "wrong password" so attackers can't tell which emails exist.
        if (user is null)
        {
            return InvalidCredentials();
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return InvalidCredentials();
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync();
        }

        return Ok(BuildResponse(user));
    }

    /// <summary>Returns the currently logged-in user. Needs a valid token.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var idValue = User.FindFirst(AppClaims.UserId)?.Value;

        if (!int.TryParse(idValue, out var userId))
        {
            return Unauthorized();
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
        {
            // The token is valid but the account was deleted.
            return Unauthorized();
        }

        return Ok(ToDto(user));
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expiresAt) = _tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToDto(user));
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.FullName, user.Email, user.Role.ToString());

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private ActionResult RegistrationClosed() =>
        StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
        {
            Title = "Registration is closed",
            Detail = "An account already exists. Log in instead.",
            Status = StatusCodes.Status403Forbidden
        });

    private ActionResult InvalidCredentials() =>
        Unauthorized(new ProblemDetails
        {
            Title = "Invalid credentials",
            Detail = "Invalid email or password.",
            Status = StatusCodes.Status401Unauthorized
        });
}
