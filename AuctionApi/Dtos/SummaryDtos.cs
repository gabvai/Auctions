namespace AuctionApi.Dtos;

/// <summary>Trumpa kategorijos informacija, įdedama į kitus resursus.</summary>
public record CategoryReferenceDto(int Id, string Name, IReadOnlyList<LinkDto> Links);

/// <summary>
/// Aukciono suvestinė – resursas, sudarytas iš visų trijų esybių (kategorija, aukcionas, statymai).
/// Skirta aukciono puslapiui: viena užklausa grąžina viską, ko reikia jį parodyti.
/// </summary>
public record AuctionSummaryDto(
    AuctionDto Auction,
    CategoryReferenceDto Category,
    decimal CurrentPrice,
    decimal? NextMinimumBid,      // Mažiausia suma kitam statymui (tik vykstančiam aukcionui)
    int BidCount,
    int UniqueBidders,
    BidDto? LeadingBid,           // Šiuo metu pirmaujantis statymas (vykstančiam aukcionui)
    BidDto? Winner,               // Laimėjęs statymas (pasibaigusiam aukcionui)
    string TimeRemaining,
    IReadOnlyList<BidDto> RecentBids,
    IReadOnlyList<LinkDto> Links);
