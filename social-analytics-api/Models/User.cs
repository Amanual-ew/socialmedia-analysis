namespace SocialAnalytics.Api.Models;

/// <summary>
/// A social media manager who logs in to the dashboard.
/// One manager owns many clients (brands), and each client has many social accounts.
/// </summary>
public class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Manager;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Client> Clients { get; set; } = new();

    public List<Upload> Uploads { get; set; } = new();
}
