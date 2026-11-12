using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Dtos;

/// <summary>Statymas, kokį grąžina API.</summary>
public record BidDto(
    int Id,
    int AuctionId,
    decimal Amount,
    string BidderName,
    DateTime CreatedAt)
{
    public IReadOnlyList<LinkDto> Links { get; init; } = [];
}

/// <summary>Naujo statymo duomenys (POST).</summary>
public class CreateBidRequest
{
    [Required(ErrorMessage = "Suma privaloma.")]
    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "Suma turi būti nuo 1 iki 100 000 000 €.")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Statytojo vardas privalomas.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Vardas turi būti nuo 2 iki 100 simbolių.")]
    public string BidderName { get; set; } = string.Empty;
}

/// <summary>Statymo atnaujinimas (PUT) – keičiama tik suma, statytojas lieka tas pats.</summary>
public class UpdateBidRequest
{
    [Required(ErrorMessage = "Suma privaloma.")]
    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "Suma turi būti nuo 1 iki 100 000 000 €.")]
    public decimal? Amount { get; set; }
}
