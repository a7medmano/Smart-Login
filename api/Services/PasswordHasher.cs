using System.Security.Cryptography;

namespace SmartLogin.Api.Services;

/// <summary>PBKDF2-SHA256, 100k iterations. Format: iterations.salt.hash (base64).</summary>
public class PasswordHasher
{
    /// <summary>Derives a new stored hash for a password. Each call uses a fresh salt.</summary>
    /// <param name="password">The plain password. It is never stored or logged.</param>
    /// <returns>The stored form, <c>iterations.salt.hash</c>, both parts base64.</returns>
    private const int Iterations = 100_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    /// <summary>Checks a typed password against a stored hash in constant time.</summary>
    /// <param name="password">The plain password to check.</param>
    /// <param name="stored">A value produced by <see cref="Hash"/>.</param>
    /// <returns><c>true</c> when the password matches; <c>false</c> for a mismatch or an unreadable stored value.</returns>
    public bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3) return false;
        if (!int.TryParse(parts[0], out var iterations)) return false;
        byte[] salt, expected;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expected = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
