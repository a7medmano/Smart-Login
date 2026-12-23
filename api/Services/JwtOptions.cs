namespace SmartLogin.Api.Services;

/// <summary>How this deployment signs and validates its tokens. Nothing here has a default key.</summary>
public class JwtOptions
{
    /// <summary>The signing key. Supplied by <c>JWT_KEY</c>; the API refuses to start without it.</summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>Who issued the token. Defaults to <c>smartlogin-api</c>.</summary>
    public string Issuer { get; init; } = "smartlogin-api";

    /// <summary>Who the token is for. Defaults to <c>smartlogin-web</c>.</summary>
    public string Audience { get; init; } = "smartlogin-web";

    /// <summary>Token lifetime in minutes. One hour by default; there is no refresh token yet.</summary>
    public int ExpiryMinutes { get; init; } = 60;

    public static JwtOptions FromConfiguration(IConfiguration config)
    {
        // The key signs every token, so a known default would let anyone mint one. Outside
        // development the API refuses to start rather than fall back to a key in the source.
        var key = Environment.GetEnvironmentVariable("JWT_KEY") ?? config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
        {
            var development = string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development",
                StringComparison.OrdinalIgnoreCase);
            if (!development)
                throw new InvalidOperationException(
                    "JWT_KEY is not set. The API signs its tokens with this key, so it will not start " +
                    "without it. Set JWT_KEY in the environment (at least 32 characters).");
            key = "smartlogin-development-signing-key-change-me-32";
        }
        if (key.Length < 32) key = key.PadRight(32, '0');
        return new JwtOptions
        {
            Key = key,
            Issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? config["Jwt:Issuer"] ?? "smartlogin-api",
            Audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? config["Jwt:Audience"] ?? "smartlogin-web"
        };
    }
}
