using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AuctionApi.Models;

namespace AuctionApi.Dtos;

/// <summary>Automobilio aukcionas, kokį grąžina API.</summary>
public record AuctionDto(
    int Id,
    int CategoryId,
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
    decimal CurrentPrice,   // Didžiausias statymas arba pradinė kaina, jei statymų dar nėra
    int BidCount,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime CreatedAt)
{
    public AuctionStatus Status => AuctionStatusRules.GetStatus(StartsAt, EndsAt, DateTime.UtcNow);

    public IReadOnlyList<LinkDto> Links { get; init; } = [];
}

/// <summary>Aukciono duomenys kūrimui (POST) ir atnaujinimui (PUT).</summary>
public class AuctionRequest : IValidatableObject
{
    [Required(ErrorMessage = "Pavadinimas privalomas.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Pavadinimas turi būti nuo 5 iki 200 simbolių.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aprašymas privalomas.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Aprašymas turi būti nuo 10 iki 2000 simbolių.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Markė privaloma.")]
    [StringLength(50, ErrorMessage = "Markė gali būti iki 50 simbolių.")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "Modelis privalomas.")]
    [StringLength(100, ErrorMessage = "Modelis gali būti iki 100 simbolių.")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "Pagaminimo metai privalomi.")]
    [Range(1900, 2100, ErrorMessage = "Pagaminimo metai turi būti tarp 1900 ir 2100.")]
    public int? Year { get; set; }

    [Required(ErrorMessage = "Rida privaloma.")]
    [Range(0, 2_000_000, ErrorMessage = "Rida turi būti nuo 0 iki 2 000 000 km.")]
    public int? MileageKm { get; set; }

    [Required(ErrorMessage = "Kuro tipas privalomas.")]
    public FuelType? FuelType { get; set; }

    [Required(ErrorMessage = "Pavarų dėžės tipas privalomas.")]
    public Transmission? Transmission { get; set; }

    [Range(typeof(decimal), "0.5", "10", ErrorMessage = "Variklio tūris turi būti nuo 0,5 iki 10 litrų.")]
    public decimal? EngineCapacity { get; set; }

    [Required(ErrorMessage = "Galia privaloma.")]
    [Range(1, 2000, ErrorMessage = "Galia turi būti nuo 1 iki 2000 kW.")]
    public int? PowerKw { get; set; }

    [Required(ErrorMessage = "Spalva privaloma.")]
    [StringLength(50, ErrorMessage = "Spalva gali būti iki 50 simbolių.")]
    public string Color { get; set; } = string.Empty;

    // VIN: 17 simbolių, be raidžių I, O ir Q (pagal ISO 3779)
    [Required(ErrorMessage = "VIN privalomas.")]
    [RegularExpression("^[A-HJ-NPR-Za-hj-npr-z0-9]{17}$",
        ErrorMessage = "VIN turi būti 17 simbolių (raidės ir skaičiai, be I, O, Q).")]
    public string Vin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Miestas privalomas.")]
    [StringLength(100, ErrorMessage = "Miestas gali būti iki 100 simbolių.")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Pradinė kaina privaloma.")]
    [Range(typeof(decimal), "1", "10000000", ErrorMessage = "Pradinė kaina turi būti nuo 1 iki 10 000 000 €.")]
    public decimal? StartingPrice { get; set; }

    [Required(ErrorMessage = "Minimalus statymo žingsnis privalomas.")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Minimalus žingsnis turi būti nuo 1 iki 1 000 000 €.")]
    public decimal? MinIncrement { get; set; }

    [Required(ErrorMessage = "Aukciono pradžia privaloma.")]
    public DateTimeOffset? StartsAt { get; set; }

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
