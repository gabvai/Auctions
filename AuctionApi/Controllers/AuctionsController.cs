using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Automobilių aukcionai konkrečioje kategorijoje.
/// Visi keliai prasideda kategorija – aukcionas pasiekiamas tik per savo kategoriją (scoping).
/// </summary>
[Route("api/categories/{categoryId:int}/auctions")]
public class AuctionsController(AuctionDbContext db) : ApiControllerBase
{
    /// <summary>Kategorijos aukcionų sąrašas.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<AuctionDto>>> GetAll(int categoryId)
    {
        if (!await CategoryExists(categoryId))
        {
            return CategoryNotFound(categoryId);
        }

        var auctions = await db.Auctions
            .Where(a => a.CategoryId == categoryId)
            .OrderBy(a => a.EndsAt)
            .SelectDto()
            .ToListAsync();

        return Ok(auctions);
    }

    /// <summary>Vienas aukcionas pagal ID.</summary>
    [HttpGet("{auctionId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuctionDto>> GetById(int categoryId, int auctionId)
    {
        var auction = await db.Auctions
            .Where(a => a.Id == auctionId && a.CategoryId == categoryId)
            .SelectDto()
            .FirstOrDefaultAsync();

        return auction is null ? AuctionNotFound(categoryId, auctionId) : Ok(auction);
    }

    /// <summary>Sukuria naują aukcioną kategorijoje.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuctionDto>> Create(int categoryId, AuctionRequest request)
    {
        if (!await CategoryExists(categoryId))
        {
            return CategoryNotFound(categoryId);
        }

        var auction = request.ToEntity(categoryId);

        if (await VinIsTaken(auction.Vin, exceptId: null))
        {
            return VinConflict(auction.Vin);
        }

        db.Auctions.Add(auction);
        await db.SaveChangesAsync();

        var dto = await db.Auctions.Where(a => a.Id == auction.Id).SelectDto().FirstAsync();

        return CreatedAtAction(nameof(GetById), new { categoryId, auctionId = auction.Id }, dto);
    }

    /// <summary>Atnaujina aukcioną (pakeičiami visi laukai).</summary>
    [HttpPut("{auctionId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuctionDto>> Update(int categoryId, int auctionId, AuctionRequest request)
    {
        var auction = await db.Auctions.FirstOrDefaultAsync(a => a.Id == auctionId && a.CategoryId == categoryId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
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

        var dto = await db.Auctions.Where(a => a.Id == auctionId).SelectDto().FirstAsync();

        return Ok(dto);
    }

    /// <summary>Ištrina aukcioną kartu su visais jo statymais.</summary>
    [HttpDelete("{auctionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int categoryId, int auctionId)
    {
        var auction = await db.Auctions.FirstOrDefaultAsync(a => a.Id == auctionId && a.CategoryId == categoryId);
        if (auction is null)
        {
            return AuctionNotFound(categoryId, auctionId);
        }

        db.Auctions.Remove(auction);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<bool> CategoryExists(int categoryId) =>
        db.Categories.AnyAsync(c => c.Id == categoryId);

    // Tas pats automobilis (VIN) negali būti dviejuose aukcionuose
    private Task<bool> VinIsTaken(string vin, int? exceptId) =>
        db.Auctions.AnyAsync(a => a.Vin == vin && a.Id != exceptId);

    private ObjectResult VinConflict(string vin) =>
        Conflict("VIN jau naudojamas", $"Automobilis su VIN {vin} jau parduodamas kitame aukcione.");
}
