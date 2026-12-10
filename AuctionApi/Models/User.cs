namespace AuctionApi.Models;

/// <summary>
/// Sistemos naudotojas. Prisijungęs gauna JWT žetoną, kuriame saugoma jo rolė.
/// Neprisijungęs lankytojas (svečias) DB neturi įrašo – jis gali tik skaityti duomenis.
/// </summary>
public class User
{
    public int Id { get; set; }

    // Prisijungimo vardas (unikalus), rodomas ir prie aukcionų bei statymų
    public required string UserName { get; set; }

    public required string Email { get; set; }

    // Slaptažodis niekada nesaugomas atviru tekstu – tik jo maiša (PBKDF2, su druska)
    public required string PasswordHash { get; set; }

    public UserRole Role { get; set; }

    public DateTime CreatedAt { get; set; }

    // Naudotojo parduodami automobiliai (1 → N)
    public List<Auction> Auctions { get; set; } = [];

    // Naudotojo statymai (1 → N)
    public List<Bid> Bids { get; set; } = [];
}

/// <summary>
/// Naudotojo rolė. DB saugoma tekstu, o JWT žetone – "role" teiginyje (claim).
/// Svečias rolės neturi – tai tiesiog užklausa be žetono.
/// </summary>
public enum UserRole
{
    Member,     // Narys: kuria savo aukcionus, stato kitų aukcionuose
    Admin,      // Administratorius: valdo kategorijas ir gali tvarkyti visų įrašus
}

/// <summary>Rolių pavadinimai [Authorize(Roles = ...)] atributams.</summary>
public static class Roles
{
    public const string Member = nameof(UserRole.Member);
    public const string Admin = nameof(UserRole.Admin);
}
