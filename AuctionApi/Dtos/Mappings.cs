using AuctionApi.Models;

namespace AuctionApi.Dtos;

/// <summary>
/// Perkėlimas tarp DB esybių (Models) ir API objektų (DTO).
/// API niekada negrąžina esybių tiesiogiai – taip kontroliuojame, kokie laukai matomi išorėje.
/// </summary>
public static class Mappings
{
    // ---------- Kategorijos ----------

    /// <summary>Kategorijų užklausą paverčia DTO; aukcionų skaičius apskaičiuojamas SQL užklausoje.</summary>
    public static IQueryable<CategoryDto> SelectDto(this IQueryable<Category> query) =>
        query.Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.Auctions.Count, c.CreatedAt));

    // ---------- Aukcionai ----------

    /// <summary>
    /// Aukcionų užklausą paverčia DTO. Dabartinė kaina ir statymų skaičius
    /// apskaičiuojami pačioje SQL užklausoje.
    /// </summary>
    public static IQueryable<AuctionDto> SelectDto(this IQueryable<Auction> query) =>
        query.Select(a => new AuctionDto(
            a.Id,
            a.CategoryId,
            a.SellerId,
            a.Seller.UserName,
            a.Title,
            a.Description,
            a.Make,
            a.Model,
            a.Year,
            a.MileageKm,
            a.FuelType,
            a.Transmission,
            a.EngineCapacity,
            a.PowerKw,
            a.Color,
            a.Vin,
            a.City,
            a.StartingPrice,
            a.MinIncrement,
            a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice,
            a.Bids.Count,
            a.StartsAt,
            a.EndsAt,
            a.CreatedAt));

    public static Auction ToEntity(this AuctionRequest request, int categoryId, int sellerId) => new()
    {
        CategoryId = categoryId,
        SellerId = sellerId,
        Title = request.Title.Trim(),
        Description = request.Description.Trim(),
        Make = request.Make.Trim(),
        Model = request.Model.Trim(),
        Year = request.Year!.Value,
        MileageKm = request.MileageKm!.Value,
        FuelType = request.FuelType!.Value,
        Transmission = request.Transmission!.Value,
        EngineCapacity = request.EngineCapacity,
        PowerKw = request.PowerKw!.Value,
        Color = request.Color.Trim(),
        Vin = request.Vin.Trim().ToUpperInvariant(),
        City = request.City.Trim(),
        StartingPrice = request.StartingPrice!.Value,
        MinIncrement = request.MinIncrement!.Value,
        StartsAt = request.StartsAt!.Value.UtcDateTime,
        EndsAt = request.EndsAt!.Value.UtcDateTime,
        CreatedAt = DateTime.UtcNow,
    };

    public static void ApplyTo(this AuctionRequest request, Auction auction)
    {
        auction.Title = request.Title.Trim();
        auction.Description = request.Description.Trim();
        auction.Make = request.Make.Trim();
        auction.Model = request.Model.Trim();
        auction.Year = request.Year!.Value;
        auction.MileageKm = request.MileageKm!.Value;
        auction.FuelType = request.FuelType!.Value;
        auction.Transmission = request.Transmission!.Value;
        auction.EngineCapacity = request.EngineCapacity;
        auction.PowerKw = request.PowerKw!.Value;
        auction.Color = request.Color.Trim();
        auction.Vin = request.Vin.Trim().ToUpperInvariant();
        auction.City = request.City.Trim();
        auction.StartingPrice = request.StartingPrice!.Value;
        auction.MinIncrement = request.MinIncrement!.Value;
        auction.StartsAt = request.StartsAt!.Value.UtcDateTime;
        auction.EndsAt = request.EndsAt!.Value.UtcDateTime;
    }

    // ---------- Statymai ----------

    /// <summary>Statymo DTO. Statymas turi būti įkeltas kartu su naudotoju (Include(b => b.User)).</summary>
    public static BidDto ToDto(this Bid bid) =>
        new(bid.Id, bid.AuctionId, bid.Amount, bid.UserId, bid.User.UserName, bid.CreatedAt);

    // ---------- Naudotojai ----------

    public static UserDto ToDto(this User user) =>
        new(user.Id, user.UserName, user.Email, user.Role, user.CreatedAt);
}
