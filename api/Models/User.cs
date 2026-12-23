namespace SmartLogin.Api.Models;

/// <summary>
/// One account. The password is only ever stored as a PBKDF2 hash; the plain value never reaches
/// the database and never leaves the request that carried it.
/// </summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
