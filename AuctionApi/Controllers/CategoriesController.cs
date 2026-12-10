using AuctionApi.Data;
using AuctionApi.Dtos;
using AuctionApi.Infrastructure;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

/// <summary>
/// Automobilių kategorijos (kėbulo tipai).
/// Skaityti gali visi (ir svečiai), kurti / keisti / trinti – tik administratorius.
/// </summary>
[Tags("Kategorijos")]
[Route("api/categories")]
public class CategoriesController(AuctionDbContext db) : ApiControllerBase
{
    /// <summary>Kategorijų sąrašas su puslapiavimu ir paieška.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResponse<CategoryDto>>> GetAll([FromQuery] CategoryQuery query)
    {
        var categories = db.Categories.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            categories = categories.Where(c =>
                c.Name.ToLower().Contains(term) || c.Description.ToLower().Contains(term));
        }

        var totalCount = await categories.CountAsync();

        var items = await categories
            .OrderBy(c => c.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .SelectDto()
            .ToListAsync();

        return Ok(Paged(
            items.Select(WithLinks).ToList(),
            query,
            totalCount,
            createLink: new LinkDto("create", ApiLinks.Categories, "POST")));
    }

    /// <summary>Viena kategorija pagal ID.</summary>
    [HttpGet("{categoryId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById(int categoryId)
    {
        var category = await FindDto(categoryId);

        return category is null ? CategoryNotFound(categoryId) : Ok(WithLinks(category));
    }

    /// <summary>Sukuria naują kategoriją.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CategoryDto>> Create(CategoryRequest request)
    {
        var name = request.Name.Trim();

        if (await NameIsTaken(name, exceptId: null))
        {
            return NameConflict(name);
        }

        var category = new Category
        {
            Name = name,
            Description = request.Description.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var dto = WithLinks((await FindDto(category.Id))!);

        // 201 Created + Location antraštė su naujo resurso adresu
        return CreatedAtAction(nameof(GetById), new { categoryId = category.Id }, dto);
    }

    /// <summary>Atnaujina kategoriją (pakeičiami visi laukai).</summary>
    [HttpPut("{categoryId:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesValidationProblem(StatusCodes.Status400BadRequest)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    [ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CategoryDto>> Update(int categoryId, CategoryRequest request)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId);
        if (category is null)
        {
            return CategoryNotFound(categoryId);
        }

        var name = request.Name.Trim();
        if (await NameIsTaken(name, exceptId: categoryId))
        {
            return NameConflict(name);
        }

        category.Name = name;
        category.Description = request.Description.Trim();
        await db.SaveChangesAsync();

        return Ok(WithLinks((await FindDto(categoryId))!));
    }

    /// <summary>Ištrina kategoriją. Kategorijos, kurioje yra aukcionų, ištrinti negalima.</summary>
    [HttpDelete("{categoryId:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    [ProducesProblem(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int categoryId)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId);
        if (category is null)
        {
            return CategoryNotFound(categoryId);
        }

        var auctionCount = await db.Auctions.CountAsync(a => a.CategoryId == categoryId);
        if (auctionCount > 0)
        {
            return Conflict(
                "Kategorijos ištrinti negalima",
                $"Kategorijoje yra aukcionų (iš viso: {auctionCount}). Pirmiausia juos ištrinkite.");
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<CategoryDto?> FindDto(int categoryId) =>
        db.Categories.Where(c => c.Id == categoryId).SelectDto().FirstOrDefaultAsync();

    private static CategoryDto WithLinks(CategoryDto dto) =>
        dto with { Links = ApiLinks.ForCategory(dto.Id, dto.AuctionCount) };

    // Pavadinimas turi būti unikalus (neatsižvelgiant į didžiąsias / mažąsias raides)
    private Task<bool> NameIsTaken(string name, int? exceptId) =>
        db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != exceptId);

    private ObjectResult NameConflict(string name) =>
        Conflict("Kategorija jau egzistuoja", $"Kategorija pavadinimu „{name}“ jau yra.");
}
