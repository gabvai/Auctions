using AuctionApi.Dtos;
using AuctionApi.Models;

namespace AuctionApi.Infrastructure;

/// <summary>
/// Visų API adresų ir hypermedia nuorodų generavimas vienoje vietoje.
/// Nuorodos priklauso nuo būsenos: pvz., "place-bid" rodoma tik vykstančiam aukcionui.
/// </summary>
public static class ApiLinks
{
    // ---------- Adresai ----------

    public const string Categories = "/api/categories";

    public static string Category(int categoryId) => $"{Categories}/{categoryId}";

    public static string Auctions(int categoryId) => $"{Category(categoryId)}/auctions";

    public static string Auction(int categoryId, int auctionId) => $"{Auctions(categoryId)}/{auctionId}";

    public static string Summary(int categoryId, int auctionId) => $"{Auction(categoryId, auctionId)}/summary";

    public static string Bids(int categoryId, int auctionId) => $"{Auction(categoryId, auctionId)}/bids";

    public static string Bid(int categoryId, int auctionId, int bidId) => $"{Bids(categoryId, auctionId)}/{bidId}";

    // ---------- Nuorodų rinkiniai ----------

    public static List<LinkDto> ForCategory(int categoryId, int auctionCount)
    {
        var links = new List<LinkDto>
        {
            new("self", Category(categoryId), "GET"),
            new("update", Category(categoryId), "PUT"),
            new("auctions", Auctions(categoryId), "GET"),
            new("create-auction", Auctions(categoryId), "POST"),
        };

        // Kategoriją su aukcionais ištrinti negalima, todėl tokios nuorodos nesiūlome
        if (auctionCount == 0)
        {
            links.Add(new("delete", Category(categoryId), "DELETE"));
        }

        return links;
    }

    public static List<LinkDto> ForAuction(int categoryId, int auctionId, AuctionStatus status)
    {
        var links = new List<LinkDto>
        {
            new("self", Auction(categoryId, auctionId), "GET"),
            new("summary", Summary(categoryId, auctionId), "GET"),
            new("category", Category(categoryId), "GET"),
            new("bids", Bids(categoryId, auctionId), "GET"),
        };

        if (status != AuctionStatus.Ended)
        {
            links.Add(new("update", Auction(categoryId, auctionId), "PUT"));
        }

        if (status == AuctionStatus.Active)
        {
            links.Add(new("place-bid", Bids(categoryId, auctionId), "POST"));
        }

        links.Add(new("delete", Auction(categoryId, auctionId), "DELETE"));

        return links;
    }

    /// <summary>Suvestinės nuorodos: pati suvestinė (self), aukcionas ir visi aukciono veiksmai.</summary>
    public static List<LinkDto> ForSummary(int categoryId, int auctionId, AuctionStatus status) =>
        ForAuction(categoryId, auctionId, status)
            .Where(l => l.Rel != "summary")
            .Select(l => l.Rel == "self" ? l with { Rel = "auction" } : l)
            .Prepend(new LinkDto("self", Summary(categoryId, auctionId), "GET"))
            .ToList();

    public static List<LinkDto> ForBid(int categoryId, int auctionId, int bidId, AuctionStatus auctionStatus)
    {
        var links = new List<LinkDto>
        {
            new("self", Bid(categoryId, auctionId, bidId), "GET"),
            new("auction", Auction(categoryId, auctionId), "GET"),
        };

        // Statymą keisti ar atšaukti galima tik vykstant aukcionui
        if (auctionStatus == AuctionStatus.Active)
        {
            links.Add(new("update", Bid(categoryId, auctionId, bidId), "PUT"));
            links.Add(new("delete", Bid(categoryId, auctionId, bidId), "DELETE"));
        }

        return links;
    }
}
