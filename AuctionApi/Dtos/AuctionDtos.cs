using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AuctionApi.Models;

namespace AuctionApi.Dtos;

/// <summary>Automobilio aukcionas, kokį grąžina API.</summary>
/// <param name="Id">Aukciono ID.</param>
/// <param name="CategoryId">Kategorijos (kėbulo tipo) ID.</param>
/// <param name="SellerId">Pardavėjo (aukciono kūrėjo) naudotojo ID.</param>
/// <param name="SellerName">Pardavėjo naudotojo vardas.</param>
/// <param name="Title">Skelbimo pavadinimas.</param>
/// <param name="Description">Automobilio aprašymas.</param>
/// <param name="Make">Markė.</param>
/// <param name="Model">Modelis.</param>
/// <param name="Year">Pagaminimo metai.</param>
/// <param name="MileageKm">Rida, km.</param>
/// <param name="FuelType">Kuro tipas.</param>
/// <param name="Transmission">Pavarų dėžės tipas.</param>
/// <param name="EngineCapacity">Variklio tūris, l (elektromobiliams – null).</param>
/// <param name="PowerKw">Galia, kW.</param>
/// <param name="Color">Spalva.</param>
/// <param name="Vin">Automobilio identifikacinis numeris (17 simbolių).</param>
/// <param name="City">Miestas, kuriame galima apžiūrėti automobilį.</param>
/// <param name="StartingPrice">Pradinė kaina, €.</param>
/// <param name="MinIncrement">Mažiausias kainos padidinimas kitam statymui, €.</param>
/// <param name="CurrentPrice">Dabartinė kaina: didžiausias statymas arba pradinė kaina, jei statymų dar nėra.</param>
/// <param name="BidCount">Statymų skaičius.</param>
/// <param name="StartsAt">Aukciono pradžia (UTC).</param>
/// <param name="EndsAt">Aukciono pabaiga (UTC).</param>
/// <param name="CreatedAt">Kada aukcionas sukurtas (UTC).</param>
public record AuctionDto(
    int Id,
    int CategoryId,
    int SellerId,
    string SellerName,
    string Title,
    string Description,
    string Make,
    string Model,
    int Year,
    int MileageKm,
    FuelType FuelType,
    Transmission Transmission,
    decimal? EngineCapacity,
    int PowerKw,
    string Color,
    string Vin,
    string City,
    decimal StartingPrice,
    decimal MinIncrement,
    decimal CurrentPrice,
    int BidCount,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime CreatedAt)
{
    /// <summary>Būsena pagal dabartinį laiką: Upcoming, Active arba Ended.</summary>
    public AuctionStatus Status => AuctionStatusRules.GetStatus(StartsAt, EndsAt, DateTime.UtcNow);

    /// <summary>Hypermedia nuorodos: ką galima daryti su šiuo aukcionu (priklauso nuo būsenos).</summary>
    public IReadOnlyList<LinkDto> Links { get; init; } = [];
}

/// <summary>Aukciono duomenys kūrimui (POST) ir atnaujinimui (PUT).</summary>
public class AuctionRequest : IValidatableObject
{
    /// <summary>Skelbimo pavadinimas (5–200 simbolių), pvz., BMW 320d Touring M Sport.</summary>
    [Required(ErrorMessage = "Pavadinimas privalomas.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Pavadinimas turi būti nuo 5 iki 200 simbolių.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Automobilio būklės, komplektacijos ir istorijos aprašymas (10–2000 simbolių).</summary>
    [Required(ErrorMessage = "Aprašymas privalomas.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Aprašymas turi būti nuo 10 iki 2000 simbolių.")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Automobilio markė, pvz., BMW.</summary>
    [Required(ErrorMessage = "Markė privaloma.")]
    [StringLength(50, ErrorMessage = "Markė gali būti iki 50 simbolių.")]
    public string Make { get; set; } = string.Empty;

    /// <summary>Modelis, pvz., 320d Touring.</summary>
    [Required(ErrorMessage = "Modelis privalomas.")]
    [StringLength(100, ErrorMessage = "Modelis gali būti iki 100 simbolių.")]
    public string Model { get; set; } = string.Empty;

    /// <summary>Pagaminimo metai (ne vėlesni nei kiti metai).</summary>
    [Required(ErrorMessage = "Pagaminimo metai privalomi.")]
    [Range(1900, 2100, ErrorMessage = "Pagaminimo metai turi būti tarp 1900 ir 2100.")]
    public int? Year { get; set; }

    /// <summary>Rida kilometrais.</summary>
    [Required(ErrorMessage = "Rida privaloma.")]
    [Range(0, 2_000_000, ErrorMessage = "Rida turi būti nuo 0 iki 2 000 000 km.")]
    public int? MileageKm { get; set; }

    /// <summary>Kuro tipas.</summary>
    [Required(ErrorMessage = "Kuro tipas privalomas.")]
    public FuelType? FuelType { get; set; }

    /// <summary>Pavarų dėžės tipas.</summary>
    [Required(ErrorMessage = "Pavarų dėžės tipas privalomas.")]
    public Transmission? Transmission { get; set; }

    /// <summary>Variklio tūris litrais. Privalomas, išskyrus elektromobilius (jiems – null).</summary>
    [Range(typeof(decimal), "0.5", "10", ErrorMessage = "Variklio tūris turi būti nuo 0,5 iki 10 litrų.")]
    public decimal? EngineCapacity { get; set; }

    /// <summary>Variklio galia kilovatais.</summary>
    [Required(ErrorMessage = "Galia privaloma.")]
    [Range(1, 2000, ErrorMessage = "Galia turi būti nuo 1 iki 2000 kW.")]
    public int? PowerKw { get; set; }

    /// <summary>Kėbulo spalva.</summary>
    [Required(ErrorMessage = "Spalva privaloma.")]
    [StringLength(50, ErrorMessage = "Spalva gali būti iki 50 simbolių.")]
    public string Color { get; set; } = string.Empty;

    /// <summary>
    /// Identifikacinis numeris: 17 simbolių be raidžių I, O, Q (ISO 3779).
    /// Unikalus – tas pats automobilis negali būti dviejuose aukcionuose.
    /// </summary>
    [Required(ErrorMessage = "VIN privalomas.")]
    [RegularExpression("^[A-HJ-NPR-Za-hj-npr-z0-9]{17}$",
        ErrorMessage = "VIN turi būti 17 simbolių (raidės ir skaičiai, be I, O, Q).")]
    public string Vin { get; set; } = string.Empty;

    /// <summary>Miestas, kuriame galima apžiūrėti automobilį.</summary>
    [Required(ErrorMessage = "Miestas privalomas.")]
    [StringLength(100, ErrorMessage = "Miestas gali būti iki 100 simbolių.")]
    public string City { get; set; } = string.Empty;

    /// <summary>Pradinė kaina, €. Pirmasis statymas turi būti ne mažesnis. Jei yra statymų – keisti negalima.</summary>
    [Required(ErrorMessage = "Pradinė kaina privaloma.")]
    [Range(typeof(decimal), "1", "10000000", ErrorMessage = "Pradinė kaina turi būti nuo 1 iki 10 000 000 €.")]
    public decimal? StartingPrice { get; set; }

    /// <summary>Mažiausias kainos padidinimas kitam statymui, €. Jei yra statymų – keisti negalima.</summary>
    [Required(ErrorMessage = "Minimalus statymo žingsnis privalomas.")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Minimalus žingsnis turi būti nuo 1 iki 1 000 000 €.")]
    public decimal? MinIncrement { get; set; }

    /// <summary>Aukciono pradžia (ISO 8601, pvz., 2026-11-20T10:00:00Z).</summary>
    [Required(ErrorMessage = "Aukciono pradžia privaloma.")]
    public DateTimeOffset? StartsAt { get; set; }

    /// <summary>Aukciono pabaiga. Turi būti ateityje ir vėliau nei pradžia.</summary>
    [Required(ErrorMessage = "Aukciono pabaiga privaloma.")]
    public DateTimeOffset? EndsAt { get; set; }

    // Lauko pavadinimas taip, kaip jis rašomas JSON'e (EngineCapacity -> engineCapacity)
    private static string Json(string propertyName) => JsonNamingPolicy.CamelCase.ConvertName(propertyName);

    /// <summary>Taisyklės, apimančios kelis laukus vienu metu.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartsAt is not null && EndsAt is not null && EndsAt <= StartsAt)
        {
            yield return new ValidationResult(
                "Aukciono pabaiga turi būti vėliau nei pradžia.", [Json(nameof(EndsAt))]);
        }

        if (EndsAt is not null && EndsAt <= DateTimeOffset.UtcNow)
        {
            yield return new ValidationResult(
                "Aukciono pabaiga turi būti ateityje.", [Json(nameof(EndsAt))]);
        }

        if (Year is not null && Year > DateTime.UtcNow.Year + 1)
        {
            yield return new ValidationResult(
                "Pagaminimo metai negali būti ateityje.", [Json(nameof(Year))]);
        }

        if (FuelType is not null and not Models.FuelType.Electric && EngineCapacity is null)
        {
            yield return new ValidationResult(
                "Variklio tūris privalomas visiems automobiliams, išskyrus elektromobilius.", [Json(nameof(EngineCapacity))]);
        }

        if (FuelType is Models.FuelType.Electric && EngineCapacity is not null)
        {
            yield return new ValidationResult(
                "Elektromobilis neturi variklio tūrio – palikite lauką tuščią.", [Json(nameof(EngineCapacity))]);
        }
    }
}
