using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Aukciono statymai. Hierarchinis kelias per visus 3 objektus:
/// /api/categories/{categoryId}/auctions/{auctionId}/bids
/// </summary>
[Route("api/categories/{categoryId:int}/auctions/{auctionId:int}/bids")]
public class BidsController(AuctionDbContext db) : ApiControllerBase
{
    /// <summary>Aukciono statymų sąrašas (didžiausias statymas pirmas).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<BidDto>>> GetAll(int categoryId, int auctionId)
    {
        if (!await AuctionExists(categoryId, auctionId))
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        var bids = await db.Bids
            .Where(b => b.AuctionId == auctionId)
            .OrderByDescending(b => b.Amount)
            .ThenBy(b => b.CreatedAt)
            .ToListAsync();

        return Ok(bids.Select(b => b.ToDto()));
    }

    /// <summary>Vienas statymas pagal ID.</summary>
    [HttpGet("{bidId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BidDto>> GetById(int categoryId, int auctionId, int bidId)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);

        return bid is null ? BidNotFound(auctionId, bidId) : Ok(bid.ToDto());
    }

    /// <summary>Atlieka naują statymą aukcione.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BidDto>> Create(int categoryId, int auctionId, CreateBidRequest request)
    {
        if (!await AuctionExists(categoryId, auctionId))
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        var bid = new Bid
        {
            AuctionId = auctionId,
            Amount = request.Amount!.Value,
            BidderName = request.BidderName.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { categoryId, auctionId, bidId = bid.Id }, bid.ToDto());
    }

    /// <summary>Atnaujina statymo sumą.</summary>
    [HttpPut("{bidId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BidDto>> Update(int categoryId, int auctionId, int bidId, UpdateBidRequest request)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);
        if (bid is null)
        {
            return BidNotFound(auctionId, bidId);
        }

        bid.Amount = request.Amount!.Value;
        await db.SaveChangesAsync();

        return Ok(bid.ToDto());
    }

    /// <summary>Atšaukia (ištrina) statymą.</summary>
    [HttpDelete("{bidId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int categoryId, int auctionId, int bidId)
    {
        var bid = await FindBid(categoryId, auctionId, bidId);
        if (bid is null)
        {
            return BidNotFound(auctionId, bidId);
        }

        db.Bids.Remove(bid);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<bool> AuctionExists(int categoryId, int auctionId) =>
        db.Auctions.AnyAsync(a => a.Id == auctionId && a.CategoryId == categoryId);

    // Statymas randamas tik tada, kai visa grandinė teisinga: kategorija → aukcionas → statymas
    private Task<Bid?> FindBid(int categoryId, int auctionId, int bidId) =>
        db.Bids.FirstOrDefaultAsync(b =>
            b.Id == bidId &&
            b.AuctionId == auctionId &&
            b.Auction.CategoryId == categoryId);
}
