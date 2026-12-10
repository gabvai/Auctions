using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Infrastructure;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Automobilių aukcionai konkrečioje kategorijoje.
/// Visi keliai prasideda kategorija – aukcionas pasiekiamas tik per savo kategoriją (scoping).
///
/// Teisės: skaityti gali visi; kurti – bet kuris prisijungęs naudotojas (jis tampa pardavėju);
/// keisti ir trinti – tik pardavėjas arba administratorius.
/// </summary>
[Tags("Aukcionai")]
[Route("api/categories/{categoryId:int}/auctions")]
public class AuctionsController(AuctionDbContext db) : ApiControllerBase
{
    /// <summary>Kategorijos aukcionų sąrašas su puslapiavimu, filtrais ir rikiavimu.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResponse<AuctionDto>>> GetAll(int categoryId, [FromQuery] AuctionQuery query)
    {
        if (!await CategoryExists(categoryId))
        {
            return CategoryNotFound(categoryId);
        }

        var now = DateTime.UtcNow;
        var auctions = db.Auctions.Where(a => a.CategoryId == categoryId);

        // ---------- Filtrai ----------

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            auctions = auctions.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.Make.ToLower().Contains(term) ||
                a.Model.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Make))
        {
            var make = query.Make.Trim().ToLower();
            auctions = auctions.Where(a => a.Make.ToLower() == make);
        }

        if (query.FuelType is not null)
        {
            auctions = auctions.Where(a => a.FuelType == query.FuelType);
        }

        if (query.Transmission is not null)
        {
            auctions = auctions.Where(a => a.Transmission == query.Transmission);
        }

        auctions = query.Status switch
        {
            AuctionStatus.Upcoming => auctions.Where(a => a.StartsAt > now),
            AuctionStatus.Active => auctions.Where(a => a.StartsAt <= now && a.EndsAt > now),
            AuctionStatus.Ended => auctions.Where(a => a.EndsAt <= now),
            _ => auctions,
        };

        // Kaina filtruojama pagal dabartinę kainą (didžiausią statymą arba pradinę kainą)
        if (query.MinPrice is not null)
        {
            auctions = auctions.Where(a => (a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice) >= query.MinPrice);
        }

        if (query.MaxPrice is not null)
        {
            auctions = auctions.Where(a => (a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice) <= query.MaxPrice);
        }

        if (query.MinYear is not null)
        {
            auctions = auctions.Where(a => a.Year >= query.MinYear);
        }

        if (query.MaxYear is not null)
        {
            auctions = auctions.Where(a => a.Year <= query.MaxYear);
        }

        if (query.MaxMileage is not null)
        {
            auctions = auctions.Where(a => a.MileageKm <= query.MaxMileage);
        }

        // ---------- Rikiavimas ----------

        IOrderedQueryable<Auction> ordered = (query.Sort ?? "endsAt") switch
        {
            "price" => auctions.OrderBy(a => a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice),
            "-price" => auctions.OrderByDescending(a => a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice),
            "year" => auctions.OrderBy(a => a.Year),
            "-year" => auctions.OrderByDescending(a => a.Year),
            "mileage" => auctions.OrderBy(a => a.MileageKm),
            "-mileage" => auctions.OrderByDescending(a => a.MileageKm),
            "createdAt" => auctions.OrderBy(a => a.CreatedAt),
            "-createdAt" => auctions.OrderByDescending(a => a.CreatedAt),
            "-endsAt" => auctions.OrderByDescending(a => a.EndsAt),
            _ => auctions.OrderBy(a => a.EndsAt),
        };

        // ---------- Puslapiavimas ----------

        var totalCount = await auctions.CountAsync();

        var items = await ordered
            .ThenBy(a => a.Id) // stabili tvarka tarp puslapių
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .SelectDto()
            .ToListAsync();

        return Ok(Paged(
            items.Select(WithLinks).ToList(),
            query,
            totalCount,
            createLink: new LinkDto("create", ApiLinks.Auctions(categoryId), "POST")));
    }

    /// <summary>Vienas aukcionas pagal ID.</summary>
    [HttpGet("{auctionId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuctionDto>> GetById(int categoryId, int auctionId)
    {
        var auction = await FindDto(categoryId, auctionId);

        return auction is null ? AuctionNotFound(categoryId, auctionId) : Ok(WithLinks(auction));
    }

    /// <summary>
    /// Aukciono suvestinė: aukcionas + kategorija + statymų statistika viename atsakyme.
    /// </summary>
    [HttpGet("{auctionId:int}/summary")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuctionSummaryDto>> GetSummary(int categoryId, int auctionId)
    {
        var auction = await FindDto(categoryId, auctionId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        var categoryName = await db.Categories
            .Where(c => c.Id == categoryId)
            .Select(c => c.Name)
            .FirstAsync();

        var bids = db.Bids.Where(b => b.AuctionId == auctionId);

        var highestBid = await bids
            .Include(b => b.User)
            .OrderByDescending(b => b.Amount)
            .ThenBy(b => b.CreatedAt)
            .FirstOrDefaultAsync();

        var recentBids = await bids
            .Include(b => b.User)
            .OrderByDescending(b => b.CreatedAt)
            .Take(5)
            .ToListAsync();

        var uniqueBidders = await bids
            .Select(b => b.UserId)
            .Distinct()
            .CountAsync();

        var status = auction.Status;
        var highestDto = highestBid is null ? null : BidWithLinks(highestBid, categoryId, status);

        var summary = new AuctionSummaryDto(
            Auction: WithLinks(auction),
            Category: new CategoryReferenceDto(
                categoryId,
                categoryName,
                [new LinkDto("self", ApiLinks.Category(categoryId), "GET")]),
            CurrentPrice: auction.CurrentPrice,
            NextMinimumBid: status == AuctionStatus.Active
                ? (highestBid is null ? auction.StartingPrice : highestBid.Amount + auction.MinIncrement)
                : null,
            BidCount: auction.BidCount,
            UniqueBidders: uniqueBidders,
            LeadingBid: status == AuctionStatus.Active ? highestDto : null,
            Winner: status == AuctionStatus.Ended ? highestDto : null,
            TimeRemaining: DescribeTime(auction, DateTime.UtcNow),
            RecentBids: recentBids.Select(b => BidWithLinks(b, categoryId, status)).ToList(),
            Links: ApiLinks.ForSummary(categoryId, auctionId, status));

        return Ok(summary);
    }

    /// <summary>Sukuria naują aukcioną kategorijoje. Pardavėju tampa prisijungęs naudotojas.</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuctionDto>> Create(int categoryId, AuctionRequest request)
    {
        if (!await CategoryExists(categoryId))
        {
            return CategoryNotFound(categoryId);
        }

        var auction = request.ToEntity(categoryId, sellerId: CurrentUserId);

        if (await VinIsTaken(auction.Vin, exceptId: null))
        {
            return VinConflict(auction.Vin);
        }

        db.Auctions.Add(auction);
        await db.SaveChangesAsync();

        var dto = WithLinks((await FindDto(categoryId, auction.Id))!);

        return CreatedAtAction(nameof(GetById), new { categoryId, auctionId = auction.Id }, dto);
    }

    /// <summary>Atnaujina aukcioną (pakeičiami visi laukai). Gali tik pardavėjas arba administratorius.</summary>
    [HttpPut("{auctionId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuctionDto>> Update(int categoryId, int auctionId, AuctionRequest request)
    {
        var auction = await db.Auctions.FirstOrDefaultAsync(a => a.Id == auctionId && a.CategoryId == categoryId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        if (!IsOwnerOrAdmin(auction.SellerId))
        {
            return Forbidden("Redaguoti aukcioną gali tik jo pardavėjas arba administratorius.");
        }

        // Pasibaigusio aukciono rezultatas galutinis – jo keisti negalima
        if (auction.GetStatus(DateTime.UtcNow) == AuctionStatus.Ended)
        {
            return Unprocessable(
                "Aukcionas pasibaigė",
                "Pasibaigusio aukciono redaguoti negalima – rezultatas galutinis.");
        }

        // Jei jau yra statymų, kainodaros keisti negalima – tai pakeistų žaidimo taisykles statytojams
        var hasBids = await db.Bids.AnyAsync(b => b.AuctionId == auctionId);
        if (hasBids && (request.StartingPrice != auction.StartingPrice || request.MinIncrement != auction.MinIncrement))
        {
            return Unprocessable(
                "Kainodaros keisti negalima",
                "Aukcione jau yra statymų, todėl pradinės kainos ir minimalaus žingsnio keisti negalima.");
        }

        var vin = request.Vin.Trim().ToUpperInvariant();
        if (await VinIsTaken(vin, exceptId: auctionId))
        {
            return VinConflict(vin);
        }

        request.ApplyTo(auction);
        await db.SaveChangesAsync();

        return Ok(WithLinks((await FindDto(categoryId, auctionId))!));
    }

    /// <summary>Ištrina aukcioną kartu su visais jo statymais. Gali tik pardavėjas arba administratorius.</summary>
    [HttpDelete("{auctionId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int categoryId, int auctionId)
    {
        var auction = await db.Auctions.FirstOrDefaultAsync(a => a.Id == auctionId && a.CategoryId == categoryId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        if (!IsOwnerOrAdmin(auction.SellerId))
        {
            return Forbidden("Ištrinti aukcioną gali tik jo pardavėjas arba administratorius.");
        }

        db.Auctions.Remove(auction);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<bool> CategoryExists(int categoryId) =>
        db.Categories.AnyAsync(c => c.Id == categoryId);

    private Task<AuctionDto?> FindDto(int categoryId, int auctionId) =>
        db.Auctions
            .Where(a => a.Id == auctionId && a.CategoryId == categoryId)
            .SelectDto()
            .FirstOrDefaultAsync();

    private static AuctionDto WithLinks(AuctionDto dto) =>
        dto with { Links = ApiLinks.ForAuction(dto.CategoryId, dto.Id, dto.Status) };

    private static BidDto BidWithLinks(Bid bid, int categoryId, AuctionStatus status) =>
        bid.ToDto() with { Links = ApiLinks.ForBid(categoryId, bid.AuctionId, bid.Id, status) };

    // Žmogui suprantamas likęs laikas, pvz., "Liko 8 d. 23 val. 15 min."
    private static string DescribeTime(AuctionDto auction, DateTime now) => auction.Status switch
    {
        AuctionStatus.Upcoming => $"Prasidės po {Duration(auction.StartsAt - now)}",
        AuctionStatus.Active => $"Liko {Duration(auction.EndsAt - now)}",
        _ => $"Pasibaigė {auction.EndsAt:yyyy-MM-dd HH:mm} (UTC)",
    };

    private static string Duration(TimeSpan span)
    {
        var parts = new List<string>();
        if (span.Days > 0) parts.Add($"{span.Days} d.");
        if (span.Hours > 0) parts.Add($"{span.Hours} val.");
        if (span.Minutes > 0) parts.Add($"{span.Minutes} min.");
        return parts.Count > 0 ? string.Join(" ", parts) : "mažiau nei minutė";
    }

    // Tas pats automobilis (VIN) negali būti dviejuose aukcionuose
    private Task<bool> VinIsTaken(string vin, int? exceptId) =>
        db.Auctions.AnyAsync(a => a.Vin == vin && a.Id != exceptId);

    private ObjectResult VinConflict(string vin) =>
        Conflict("VIN jau naudojamas", $"Automobilis su VIN {vin} jau parduodamas kitame aukcione.");
}
