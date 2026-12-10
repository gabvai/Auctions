using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Dtos;

/// <summary>Statymas, kokį grąžina API.</summary>
/// <param name="Id">Statymo ID.</param>
/// <param name="AuctionId">Aukciono ID.</param>
/// <param name="Amount">Statymo suma, €.</param>
/// <param name="BidderId">Statytojo naudotojo ID.</param>
/// <param name="BidderName">Statytojo naudotojo vardas.</param>
/// <param name="CreatedAt">Kada statymas atliktas (UTC).</param>
public record BidDto(
    int Id,
    int AuctionId,
    decimal Amount,
    int BidderId,
    string BidderName,
    DateTime CreatedAt)
{
    public IReadOnlyList<LinkDto> Links { get; init; } = [];
}

/// <summary>Naujo statymo duomenys (POST). Statytojas nustatomas pagal JWT žetoną.</summary>
public class CreateBidRequest
{
    /// <summary>Statymo suma, €. Turi būti ne mažesnė nei dabartinė kaina + minimalus žingsnis (pirmasis – ne mažesnis nei pradinė kaina).</summary>
    [Required(ErrorMessage = "Suma privaloma.")]
    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "Suma turi būti nuo 1 iki 100 000 000 €.")]
    public decimal? Amount { get; set; }
}

/// <summary>Statymo atnaujinimas (PUT) – keičiama tik suma, statytojas lieka tas pats.</summary>
public class UpdateBidRequest
{
    /// <summary>Nauja suma, €. Turi būti didesnė už esamą ir ne mažesnė nei didžiausias aukciono statymas + minimalus žingsnis.</summary>
    [Required(ErrorMessage = "Suma privaloma.")]
    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "Suma turi būti nuo 1 iki 100 000 000 €.")]
    public decimal? Amount { get; set; }
}
