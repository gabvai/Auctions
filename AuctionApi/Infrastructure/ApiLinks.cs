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
    // Kiekvienas adresas sudaromas iš ankstesnio, todėl hierarchija matosi pačiame URL:
    // /api/categories/1/auctions/5/bids/3

    // /api/categories
    public const string Categories = "/api/categories";

    // /api/categories/1
    public static string Category(int categoryId) => $"{Categories}/{categoryId}";

    // /api/categories/1/auctions
    public static string Auctions(int categoryId) => $"{Category(categoryId)}/auctions";

    // /api/categories/1/auctions/5
    public static string Auction(int categoryId, int auctionId) => $"{Auctions(categoryId)}/{auctionId}";

    // /api/categories/1/auctions/5/summary
    public static string Summary(int categoryId, int auctionId) => $"{Auction(categoryId, auctionId)}/summary";

    // /api/categories/1/auctions/5/bids
    public static string Bids(int categoryId, int auctionId) => $"{Auction(categoryId, auctionId)}/bids";

    // /api/categories/1/auctions/5/bids/3
    public static string Bid(int categoryId, int auctionId, int bidId) => $"{Bids(categoryId, auctionId)}/{bidId}";

    // ---------- Nuorodų rinkiniai ----------
    // Kiekviena nuoroda = (rel – ką ji reiškia, href – adresas, method – HTTP metodas)

    /// <summary>Kategorijos nuorodos.</summary>
    public static List<LinkDto> ForCategory(int categoryId, int auctionCount)
    {
        // Nuorodos, kurios rodomos visada
        var links = new List<LinkDto>
        {
            new("self", Category(categoryId), "GET"),              // ši kategorija
            new("update", Category(categoryId), "PUT"),            // redaguoti kategoriją
            new("auctions", Auctions(categoryId), "GET"),          // kategorijos aukcionų sąrašas
            new("create-auction", Auctions(categoryId), "POST"),   // sukurti aukcioną šioje kategorijoje
        };

        // Kategoriją su aukcionais ištrinti negalima, todėl tokios nuorodos nesiūlome
        if (auctionCount == 0)
        {
            links.Add(new("delete", Category(categoryId), "DELETE"));
        }

        return links;
    }

    /// <summary>Aukciono nuorodos – priklauso nuo aukciono būsenos.</summary>
    public static List<LinkDto> ForAuction(int categoryId, int auctionId, AuctionStatus status)
    {
        // Nuorodos, kurios rodomos visada
        var links = new List<LinkDto>
        {
            new("self", Auction(categoryId, auctionId), "GET"),       // šis aukcionas
            new("summary", Summary(categoryId, auctionId), "GET"),    // aukciono suvestinė
            new("category", Category(categoryId), "GET"),             // tėvinė kategorija
            new("bids", Bids(categoryId, auctionId), "GET"),          // aukciono statymų sąrašas
        };

        // Redaguoti galima tik nepasibaigusį aukcioną (pasibaigusio rezultatas galutinis)
        if (status != AuctionStatus.Ended)
        {
            links.Add(new("update", Auction(categoryId, auctionId), "PUT"));
        }

        // Statyti galima tik vykstant aukcionui
        if (status == AuctionStatus.Active)
        {
            links.Add(new("place-bid", Bids(categoryId, auctionId), "POST"));
        }

        // Ištrinti aukcioną galima visada (jo statymai ištrinami kartu – Cascade)
        links.Add(new("delete", Auction(categoryId, auctionId), "DELETE"));

        return links;
    }

    /// <summary>Suvestinės nuorodos: pati suvestinė (self), aukcionas ir visi aukciono veiksmai.</summary>
    public static List<LinkDto> ForSummary(int categoryId, int auctionId, AuctionStatus status) =>
        ForAuction(categoryId, auctionId, status)                                    // paimamos aukciono nuorodos
            .Where(l => l.Rel != "summary")                                          // be nuorodos į save pačią
            .Select(l => l.Rel == "self" ? l with { Rel = "auction" } : l)           // aukciono "self" pervadinamas į "auction"
            .Prepend(new LinkDto("self", Summary(categoryId, auctionId), "GET"))     // "self" dabar rodo į suvestinę
            .ToList();

    /// <summary>Statymo nuorodos – priklauso nuo aukciono būsenos.</summary>
    public static List<LinkDto> ForBid(int categoryId, int auctionId, int bidId, AuctionStatus auctionStatus)
    {
        // Nuorodos, kurios rodomos visada
        var links = new List<LinkDto>
        {
            new("self", Bid(categoryId, auctionId, bidId), "GET"),     // šis statymas
            new("auction", Auction(categoryId, auctionId), "GET"),     // tėvinis aukcionas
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
