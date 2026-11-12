using System.ComponentModel.DataAnnotations;
using AuctionApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace AuctionApi.Dtos;

/// <summary>Puslapiavimo parametrai, bendri visiems sąrašams: ?page=1&amp;pageSize=10</summary>
public class PagingQuery
{
    public const int MaxPageSize = 50;

    /// <summary>Puslapio numeris (nuo 1).</summary>
    [FromQuery(Name = "page")]
    [Range(1, 100_000, ErrorMessage = "Puslapio numeris turi būti nuo 1 iki 100 000.")]
    public int Page { get; set; } = 1;

    /// <summary>Įrašų skaičius puslapyje (1–50).</summary>
    [FromQuery(Name = "pageSize")]
    [Range(1, MaxPageSize, ErrorMessage = "Puslapio dydis turi būti nuo 1 iki 50.")]
    public int PageSize { get; set; } = 10;
}

/// <summary>Kategorijų sąrašo filtrai.</summary>
public class CategoryQuery : PagingQuery
{
    /// <summary>Paieška pavadinime ir aprašyme.</summary>
    [FromQuery(Name = "search")]
    [StringLength(100, ErrorMessage = "Paieškos tekstas gali būti iki 100 simbolių.")]
    public string? Search { get; set; }
}

/// <summary>Aukcionų sąrašo filtrai ir rikiavimas.</summary>
public class AuctionQuery : PagingQuery, IValidatableObject
{
    /// <summary>Paieška pavadinime, markėje ir modelyje.</summary>
    [FromQuery(Name = "search")]
    [StringLength(100, ErrorMessage = "Paieškos tekstas gali būti iki 100 simbolių.")]
    public string? Search { get; set; }

    /// <summary>Tiksli markė, pvz., BMW.</summary>
    [FromQuery(Name = "make")]
    [StringLength(50, ErrorMessage = "Markė gali būti iki 50 simbolių.")]
    public string? Make { get; set; }

    [FromQuery(Name = "fuelType")]
    public FuelType? FuelType { get; set; }

    [FromQuery(Name = "transmission")]
    public Transmission? Transmission { get; set; }

    /// <summary>Upcoming – dar neprasidėję, Active – vykstantys, Ended – pasibaigę.</summary>
    [FromQuery(Name = "status")]
    public AuctionStatus? Status { get; set; }

    /// <summary>Mažiausia dabartinė kaina (€).</summary>
    [FromQuery(Name = "minPrice")]
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Kaina turi būti nuo 0 iki 100 000 000 €.")]
    public decimal? MinPrice { get; set; }

    /// <summary>Didžiausia dabartinė kaina (€).</summary>
    [FromQuery(Name = "maxPrice")]
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Kaina turi būti nuo 0 iki 100 000 000 €.")]
    public decimal? MaxPrice { get; set; }

    [FromQuery(Name = "minYear")]
    [Range(1900, 2100, ErrorMessage = "Metai turi būti tarp 1900 ir 2100.")]
    public int? MinYear { get; set; }

    [FromQuery(Name = "maxYear")]
    [Range(1900, 2100, ErrorMessage = "Metai turi būti tarp 1900 ir 2100.")]
    public int? MaxYear { get; set; }

    /// <summary>Didžiausia rida (km).</summary>
    [FromQuery(Name = "maxMileage")]
    [Range(0, 2_000_000, ErrorMessage = "Rida turi būti nuo 0 iki 2 000 000 km.")]
    public int? MaxMileage { get; set; }

    /// <summary>
    /// Rikiavimas: endsAt, price, year, mileage, createdAt. Minusas priekyje – mažėjančiai (pvz., -price).
    /// Numatytasis – endsAt (greičiausiai besibaigiantys pirmi).
    /// </summary>
    [FromQuery(Name = "sort")]
    [RegularExpression("^-?(endsAt|price|year|mileage|createdAt)$",
        ErrorMessage = "Rikiuoti galima pagal: endsAt, price, year, mileage, createdAt (su '-' – mažėjančiai).")]
    public string? Sort { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult("minPrice negali būti didesnė už maxPrice.", ["minPrice"]);
        }

        if (MinYear > MaxYear)
        {
            yield return new ValidationResult("minYear negali būti didesni už maxYear.", ["minYear"]);
        }
    }
}

/// <summary>Statymų sąrašo filtrai.</summary>
public class BidQuery : PagingQuery, IValidatableObject
{
    [FromQuery(Name = "minAmount")]
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Suma turi būti nuo 0 iki 100 000 000 €.")]
    public decimal? MinAmount { get; set; }

    [FromQuery(Name = "maxAmount")]
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Suma turi būti nuo 0 iki 100 000 000 €.")]
    public decimal? MaxAmount { get; set; }

    /// <summary>Paieška pagal statytojo vardą.</summary>
    [FromQuery(Name = "bidderName")]
    [StringLength(100, ErrorMessage = "Vardas gali būti iki 100 simbolių.")]
    public string? BidderName { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinAmount > MaxAmount)
        {
            yield return new ValidationResult("minAmount negali būti didesnė už maxAmount.", ["minAmount"]);
        }
    }
}
