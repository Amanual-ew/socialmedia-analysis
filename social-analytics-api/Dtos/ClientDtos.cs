using System.ComponentModel.DataAnnotations;

namespace SocialAnalytics.Api.Dtos;

public class ClientRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Industry { get; set; }
}

public record ClientDto(
    int Id,
    string Name,
    string? Industry,
    DateTime CreatedAt,
    int AccountCount);

public record ClientDetailDto(
    int Id,
    string Name,
    string? Industry,
    DateTime CreatedAt,
    List<AccountDto> Accounts);
