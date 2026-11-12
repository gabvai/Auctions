namespace AuctionApi.Models;

/// <summary>
/// Statymas – naudotojo pasiūlyta suma konkrečiam aukcionui.
/// </summary>
public class Bid
{
    public int Id { get; set; }

    // Išorinis raktas į aukcioną
    public int AuctionId { get; set; }
    public Auction Auction { get; set; } = null!;

    public decimal Amount { get; set; }

    // 2 laboratoriniame bus pakeista į naudotojo ID (kai atsiras autentifikacija)
    public required string BidderName { get; set; }

    public DateTime CreatedAt { get; set; }
}
