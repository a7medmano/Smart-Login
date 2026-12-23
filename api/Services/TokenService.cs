using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SmartLogin.Api.Models;

namespace SmartLogin.Api.Services;

/// <summary>Issues the signed bearer token the page sends on every protected call.</summary>
/// <param name="options">The key, issuer, audience and lifetime read from the environment.</param>
public class TokenService(JwtOptions options)
{
    /// <summary>Signs a token for one account.</summary>
    /// <param name="user">The account the token speaks for; only its id, email and name are claimed.</param>
    /// <param name="expiresAt">Set to the moment the token stops being accepted.</param>
    /// <returns>The compact JWT as a string.</returns>
    public string CreateToken(User user, out DateTimeOffset expiresAt)
    {
        expiresAt = DateTimeOffset.UtcNow.AddMinutes(options.ExpiryMinutes);
        var claims = new[]
        {
            new Claim("id", user.Id.ToString()),
            new Claim("name", user.Name),
            new Claim("email", user.Email)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
