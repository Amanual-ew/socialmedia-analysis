using System.ComponentModel.DataAnnotations;

namespace SocialAnalytics.Api.Dtos;

public class RegisterRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

public record UserDto(int Id, string FullName, string Email, string Role);

public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);

/// <summary>Tells the React app whether to show the "create your account" screen or the login screen.</summary>
public record RegistrationStatusDto(bool RegistrationOpen);
