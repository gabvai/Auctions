using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Infrastructure;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Aukciono statymai. Hierarchinis kelias per visus 3 objektus:
/// /api/categories/{categoryId}/auctions/{auctionId}/bids
///
/// Verslo taisyklės (pažeidus – 422):
///  • statyti, keisti ir atšaukti statymus galima tik vykstant aukcionui;
///  • statymas turi būti ne mažesnis nei dabartinė kaina + minimalus žingsnis
///    (pirmasis – ne mažesnis nei pradinė kaina);
///  • pirmaujantis statytojas negali perstatyti pats savęs nauju statymu;
///  • esamą statymą galima tik padidinti.
///
/// Teisės (pažeidus – 401 be žetono, 403 su žetonu):
///  • skaityti gali visi;
///  • statyti gali bet kuris prisijungęs naudotojas, išskyrus patį pardavėją;
///  • padidinti statymą gali tik jo autorius;
///  • atšaukti – autorius arba administratorius.
/// </summary>
[Tags("Statymai")]
[Route("api/categories/{categoryId:int}/auctions/{auctionId:int}/bids")]
public class BidsController(AuctionDbContext db) : ApiControllerBase
{
    /// <summary>Aukciono statymų sąrašas (didžiausias statymas pirmas) su puslapiavimu ir filtrais.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResponse<BidDto>>> GetAll(int categoryId, int auctionId, [FromQuery] BidQuery query)
    {
        var auction = await FindAuction(categoryId, auctionId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        var bids = db.Bids.Where(b => b.AuctionId == auctionId);

        if (query.MinAmount is not null)
        {
            bids = bids.Where(b => b.Amount >= query.MinAmount);
        }

        if (query.MaxAmount is not null)
        {
            bids = bids.Where(b => b.Amount <= query.MaxAmount);
        }

        if (!string.IsNullOrWhiteSpace(query.BidderName))
        {
            var term = query.BidderName.Trim().ToLower();
            bids = bids.Where(b => b.User.UserName.ToLower().Contains(term));
        }

        var totalCount = await bids.CountAsync();

        var items = await bids
            .Include(b => b.User)
            .OrderByDescending(b => b.Amount)
            .ThenBy(b => b.CreatedAt)
            .ThenBy(b => b.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var status = auction.GetStatus(DateTime.UtcNow);
        var createLink = status == AuctionStatus.Active
            ? new LinkDto("create", ApiLinks.Bids(categoryId, auctionId), "POST")
            : null;

        return Ok(Paged(
            items.Select(b => WithLinks(b, categoryId, status)).ToList(),
            query,
            totalCount,
            createLink));
    }

    /// <summary>Vienas statymas pagal ID.</summary>
    [HttpGet("{bidId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BidDto>> GetById(int categoryId, int auctionId, int bidId)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);

        return bid is null
            ? BidNotFound(auctionId, bidId)
            : Ok(WithLinks(bid, categoryId, bid.Auction.GetStatus(DateTime.UtcNow)));
    }

    /// <summary>Atlieka naują statymą aukcione. Statytoju tampa prisijungęs naudotojas.</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BidDto>> Create(int categoryId, int auctionId, CreateBidRequest request)
    {
        var auction = await FindAuction(categoryId, auctionId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        var userId = CurrentUserId;

        // Pardavėjas negali kelti savo paties automobilio kainos
        if (auction.SellerId == userId)
        {
            return Forbidden("Negalima statyti savo paties aukcione.");
        }

        var status = auction.GetStatus(DateTime.UtcNow);
        if (status != AuctionStatus.Active)
        {
            return AuctionNotActive(status, "Statyti");
        }

        var amount = request.Amount!.Value;
        var highestBid = await HighestBid(auctionId);

        if (highestBid is not null && highestBid.UserId == userId)
        {
            return Unprocessable(
                "Jūs jau pirmaujate",
                $"Jūs jau turite didžiausią statymą ({Money(highestBid.Amount)}). Padidinkite esamą statymą (PUT).");
        }

        var minimum = highestBid is null ? auction.StartingPrice : highestBid.Amount + auction.MinIncrement;
        if (amount < minimum)
        {
            return TooLow(minimum);
        }

        var bid = new Bid
        {
            AuctionId = auctionId,
            Amount = amount,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
        };

        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        await db.Entry(bid).Reference(b => b.User).LoadAsync();   // statytojo vardui atsakyme

        return CreatedAtAction(
            nameof(GetById),
            new { categoryId, auctionId, bidId = bid.Id },
            WithLinks(bid, categoryId, status));
    }

    /// <summary>Padidina statymo sumą. Gali tik statymo autorius.</summary>
    [HttpPut("{bidId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BidDto>> Update(int categoryId, int auctionId, int bidId, UpdateBidRequest request)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);
        if (bid is null)
        {
            return BidNotFound(auctionId, bidId);
        }

        // Svetimo statymo sumos keisti negali niekas, net administratorius – tai būtų statymas kito vardu
        if (bid.UserId != CurrentUserId)
        {
            return Forbidden("Keisti statymą gali tik jo autorius.");
        }

        var status = bid.Auction.GetStatus(DateTime.UtcNow);
        if (status != AuctionStatus.Active)
        {
            return AuctionNotActive(status, "Keisti statymą");
        }

        var amount = request.Amount!.Value;
        if (amount <= bid.Amount)
        {
            return Unprocessable(
                "Statymą galima tik padidinti",
                $"Dabartinis statymas yra {Money(bid.Amount)}. Nauja suma turi būti didesnė.");
        }

        // Padidintas statymas turi viršyti didžiausią aukciono statymą bent minimaliu žingsniu
        var highestAmount = await db.Bids.Where(b => b.AuctionId == auctionId).MaxAsync(b => b.Amount);
        var minimum = highestAmount + bid.Auction.MinIncrement;
        if (amount < minimum)
        {
            return TooLow(minimum);
        }

        bid.Amount = amount;
        await db.SaveChangesAsync();

        return Ok(WithLinks(bid, categoryId, status));
    }

    /// <summary>Atšaukia (ištrina) statymą. Galima tik vykstant aukcionui; gali autorius arba administratorius.</summary>
    [HttpDelete("{bidId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(int categoryId, int auctionId, int bidId)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);
        if (bid is null)
        {
            return BidNotFound(auctionId, bidId);
        }

        if (!IsOwnerOrAdmin(bid.UserId))
        {
            return Forbidden("Atšaukti statymą gali tik jo autorius arba administratorius.");
        }

        var status = bid.Auction.GetStatus(DateTime.UtcNow);
        if (status != AuctionStatus.Active)
        {
            return AuctionNotActive(status, "Atšaukti statymą");
        }

        db.Bids.Remove(bid);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<Auction?> FindAuction(int categoryId, int auctionId) =>
        db.Auctions.FirstOrDefaultAsync(a => a.Id == auctionId && a.CategoryId == categoryId);

    // Statymas randamas tik tada, kai visa grandinė teisinga: kategorija → aukcionas → statymas
    private Task<Bid?> FindBid(int categoryId, int auctionId, int bidId) =>
        db.Bids
            .Include(b => b.Auction)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b =>
                b.Id == bidId &&
                b.AuctionId == auctionId &&
                b.Auction.CategoryId == categoryId);

    private Task<Bid?> HighestBid(int auctionId) =>
        db.Bids
            .Where(b => b.AuctionId == auctionId)
            .OrderByDescending(b => b.Amount)
            .FirstOrDefaultAsync();

    private static BidDto WithLinks(Bid bid, int categoryId, AuctionStatus status) =>
        bid.ToDto() with { Links = ApiLinks.ForBid(categoryId, bid.AuctionId, bid.Id, status) };

    private ObjectResult TooLow(decimal minimum) =>
        Unprocessable("Per mažas statymas", $"Mažiausia galima suma: {Money(minimum)}.");
}
