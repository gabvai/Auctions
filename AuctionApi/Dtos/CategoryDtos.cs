using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Dtos;

/// <summary>Kategorija, kokią grąžina API.</summary>
public record CategoryDto(
    int Id,
    string Name,
    string Description,
    int AuctionCount,
    DateTime CreatedAt)
{
    public IReadOnlyList<LinkDto> Links { get; init; } = [];
}

/// <summary>Kategorijos duomenys kūrimui (POST) ir atnaujinimui (PUT).</summary>
public class CategoryRequest
{
    /// <summary>Kategorijos pavadinimas (unikalus, 2–100 simbolių), pvz., Sedanas.</summary>
    [Required(ErrorMessage = "Pavadinimas privalomas.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Pavadinimas turi būti nuo 2 iki 100 simbolių.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Kategorijos aprašymas (10–1000 simbolių).</summary>
    [Required(ErrorMessage = "Aprašymas privalomas.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Aprašymas turi būti nuo 10 iki 1000 simbolių.")]
    public string Description { get; set; } = string.Empty;
}
