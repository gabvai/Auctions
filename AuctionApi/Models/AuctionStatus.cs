namespace AuctionApi.Models;

/// <summary>Aukciono būsena, apskaičiuojama pagal pradžios ir pabaigos laiką.</summary>
public enum AuctionStatus
{
    Upcoming,   // Dar neprasidėjo
    Active,     // Vyksta – galima statyti
    Ended,      // Pasibaigė – laimėtojas nustatytas, nieko keisti negalima
}

public static class AuctionStatusRules
{
    public static AuctionStatus GetStatus(DateTime startsAt, DateTime endsAt, DateTime now) =>
        now < startsAt ? AuctionStatus.Upcoming
        : now < endsAt ? AuctionStatus.Active
        : AuctionStatus.Ended;

    public static AuctionStatus GetStatus(this Auction auction, DateTime now) =>
        GetStatus(auction.StartsAt, auction.EndsAt, now);
}
