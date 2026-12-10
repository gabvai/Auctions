using AuctionApi.Auth;
using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Infrastructure;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Registracija ir prisijungimas. Prisijungus grąžinamas JWT žetonas,
/// kuriame saugomas naudotojo ID ir ROLĖ (Member arba Admin).
/// </summary>
[Tags("Autentifikacija")]
[Route("api/auth")]
public class AuthController(AuctionDbContext db, TokenService tokens, IPasswordHasher<User> hasher) : ApiControllerBase
{
    /// <summary>Užregistruoja naują naudotoją (rolė visada Member).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request)
    {
        var userName = request.UserName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.UserName.ToLower() == userName.ToLower()))
        {
            return Conflict("Vardas užimtas", $"Naudotojas „{userName}“ jau egzistuoja.");
        }

        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            return Conflict("El. paštas užimtas", $"El. paštas {email} jau užregistruotas.");
        }

        // Rolė nustatoma serveryje – klientas negali pats užsiregistruoti administratoriumi
        var user = new User
        {
            UserName = userName,
            Email = email,
            PasswordHash = string.Empty,
            Role = UserRole.Member,
            CreatedAt = DateTime.UtcNow,
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return Created("/api/auth/me", user.ToDto());
    }

    /// <summary>Prisijungia ir gauna JWT žetoną.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        var userName = request.UserName.Trim();
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName.ToLower() == userName.ToLower());

        // Ta pati klaida ir neegzistuojančiam vardui, ir blogam slaptažodžiui –
        // kad nebūtų galima išsiaiškinti, kokie naudotojai egzistuoja
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Neteisingi prisijungimo duomenys",
                detail: "Neteisingas naudotojo vardas arba slaptažodis.");
        }

        var (token, expiresAt) = tokens.CreateToken(user);

        return Ok(new TokenResponse(token, "Bearer", expiresAt, user.ToDto()));
    }

    /// <summary>Prisijungusio naudotojo informacija (pagal žetoną).</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());

        // Žetonas galioja, bet naudotojas jau ištrintas iš DB
        return user is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Naudotojas nerastas",
                detail: "Žetone nurodytas naudotojas nebeegzistuoja. Prisijunkite iš naujo.")
            : Ok(user.ToDto());
    }
}
