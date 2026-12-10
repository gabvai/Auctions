using System.ComponentModel.DataAnnotations;
using AuctionApi.Models;

namespace AuctionApi.Dtos;

/// <summary>Registracijos duomenys. Nauji naudotojai visada gauna rolę Member.</summary>
public class RegisterRequest : IValidatableObject
{
    /// <summary>Prisijungimo vardas (3–50 simbolių: lotyniškos raidės, skaičiai, „.“, „_“, „-“), pvz., ieva.m</summary>
    [Required(ErrorMessage = "Naudotojo vardas privalomas.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]{3,50}$",
        ErrorMessage = "Vardas turi būti 3–50 simbolių: lotyniškos raidės, skaičiai, „.“, „_“ arba „-“.")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>El. pašto adresas (unikalus).</summary>
    [Required(ErrorMessage = "El. paštas privalomas.")]
    [EmailAddress(ErrorMessage = "Neteisingas el. pašto adresas.")]
    [StringLength(254, ErrorMessage = "El. paštas per ilgas.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Slaptažodis (8–100 simbolių, bent viena raidė ir vienas skaičius).</summary>
    [Required(ErrorMessage = "Slaptažodis privalomas.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Slaptažodis turi būti nuo 8 iki 100 simbolių.")]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Password.Length > 0 && (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit)))
        {
            yield return new ValidationResult(
                "Slaptažodyje turi būti bent viena raidė ir vienas skaičius.", [nameof(Password)]);
        }
    }
}

/// <summary>Prisijungimo duomenys.</summary>
public class LoginRequest
{
    /// <summary>Naudotojo vardas.</summary>
    [Required(ErrorMessage = "Naudotojo vardas privalomas.")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>Slaptažodis.</summary>
    [Required(ErrorMessage = "Slaptažodis privalomas.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Naudotojo informacija (be slaptažodžio).</summary>
public record UserDto(int Id, string UserName, string Email, UserRole Role, DateTime CreatedAt);

/// <summary>
/// Sėkmingo prisijungimo atsakymas. accessToken siunčiamas kitose užklausose
/// antraštėje: Authorization: Bearer &lt;accessToken&gt;
/// </summary>
public record TokenResponse(string AccessToken, string TokenType, DateTime ExpiresAt, UserDto User);
