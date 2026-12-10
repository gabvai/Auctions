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

    // Statytojas – prisijungęs naudotojas (ID paimamas iš JWT žetono, ne iš užklausos turinio)
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
