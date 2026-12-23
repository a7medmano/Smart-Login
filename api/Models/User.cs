namespace SmartLogin.Api.Models;

/// <summary>
/// One account. The password is only ever stored as a PBKDF2 hash; the plain value never reaches
/// the database and never leaves the request that carried it.
/// </summary>
public class User
{
    /// <summary>The account's identity. Generated here so a row is complete before it is saved.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The name as typed, trimmed. One to three capitalised words, enforced by validation.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The address, stored lower case so two accounts cannot differ only by case.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The PBKDF2 stored form from <c>PasswordHasher</c>. Never the plain password.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>When the account was created, in UTC.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
