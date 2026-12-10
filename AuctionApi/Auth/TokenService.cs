using System.Security.Claims;
using System.Text;
using AuctionApi.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuctionApi.Auth;

/// <summary>
/// Sukuria pasirašytą JWT žetoną prisijungusiam naudotojui.
/// Žetone saugoma: naudotojo ID (sub), vardas (name) ir ROLĖ (role).
/// Serveris rolės iš DB kiekvienai užklausai neskaito – ją ima iš žetono.
/// </summary>
public class TokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions jwt = options.Value;

    public (string Token, DateTime ExpiresAt) CreateToken(User user)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(jwt.ExpiresMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(AuthClaims.UserId, user.Id.ToString()),
                new Claim(AuthClaims.UserName, user.UserName),
                new Claim(AuthClaims.Role, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),   // unikalus žetono ID
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(jwt.Key), SecurityAlgorithms.HmacSha256),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }

    public static SymmetricSecurityKey SigningKey(string key) => new(Encoding.UTF8.GetBytes(key));
}

/// <summary>Teiginių (claims) pavadinimai žetone – trumpi, kaip JWT standarte.</summary>
public static class AuthClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;   // "sub"
    public const string UserName = "name";
    public const string Role = "role";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Prisijungusio naudotojo ID iš žetono ("sub").</summary>
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(AuthClaims.UserId)
                  ?? throw new InvalidOperationException("Žetone nėra naudotojo ID."));

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
}
