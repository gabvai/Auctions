namespace AuctionApi.Models;

/// <summary>
/// Aukcionas – viena parduodama prekė su pradine kaina ir trukme.
/// Priklauso vienai kategorijai, turi daug statymų.
/// </summary>
public class Auction
{
    public int Id { get; set; }

    // Išorinis raktas į kategoriją
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public required string Title { get; set; }

    public required string Description { get; set; }

    public decimal StartingPrice { get; set; }

    // Mažiausias leistinas kainos padidinimas kitam statymui
    public decimal MinIncrement { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigacinė savybė: vienas aukcionas turi daug statymų (1 → N)
    public List<Bid> Bids { get; set; } = [];
}
