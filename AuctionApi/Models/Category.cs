namespace AuctionApi.Models;

/// <summary>
/// Automobilių kategorija pagal kėbulo tipą (pvz., Sedanas, Universalas, Visureigis).
/// Hierarchijos viršus: Kategorija → Aukcionas → Statymas.
/// </summary>
public class Category
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigacinė savybė: viena kategorija turi daug aukcionų (1 → N)
    public List<Auction> Auctions { get; set; } = [];
}
