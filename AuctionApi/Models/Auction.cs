namespace AuctionApi.Models;

/// <summary>
/// Automobilio aukcionas – vienas parduodamas automobilis su pradine kaina ir trukme.
/// Priklauso vienai kategorijai (kėbulo tipui), turi daug statymų.
/// </summary>
public class Auction
{
    public int Id { get; set; }

    // Išorinis raktas į kategoriją (kėbulo tipą)
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    // Pardavėjas – naudotojas, sukūręs aukcioną. Tik jis (arba administratorius) gali jį keisti ir trinti.
    public int SellerId { get; set; }
    public User Seller { get; set; } = null!;

    // Skelbimo pavadinimas, pvz., "BMW 320d Touring M Sport"
    public required string Title { get; set; }

    public required string Description { get; set; }

    // --- Automobilio duomenys ---

    public required string Make { get; set; }          // Markė, pvz., "BMW"

    public required string Model { get; set; }         // Modelis, pvz., "320d Touring"

    public int Year { get; set; }                       // Pagaminimo metai

    public int MileageKm { get; set; }                  // Rida kilometrais

    public FuelType FuelType { get; set; }

    public Transmission Transmission { get; set; }

    public decimal? EngineCapacity { get; set; }        // Variklio tūris litrais (elektromobiliams – null)

    public int PowerKw { get; set; }                    // Galia kilovatais

    public required string Color { get; set; }

    public required string Vin { get; set; }            // 17 simbolių identifikacinis numeris (unikalus)

    public required string City { get; set; }          // Kur galima apžiūrėti automobilį

    // --- Aukciono duomenys ---

    public decimal StartingPrice { get; set; }

    // Mažiausias leistinas kainos padidinimas kitam statymui
    public decimal MinIncrement { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigacinė savybė: vienas aukcionas turi daug statymų (1 → N)
    public List<Bid> Bids { get; set; } = [];
}
