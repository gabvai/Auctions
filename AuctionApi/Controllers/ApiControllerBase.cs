using System.Globalization;
using AuctionApi.Auth;
using AuctionApi.Dtos;
using AuctionApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace AuctionApi.Controllers;

/// <summary>
/// Bendri visų kontrolerių pagalbiniai metodai: vienodo formato klaidų atsakymai (ProblemDetails, RFC 9457).
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    private static readonly CultureInfo Lithuanian = CultureInfo.GetCultureInfo("lt-LT");

    protected ObjectResult CategoryNotFound(int categoryId) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Kategorija nerasta",
            detail: $"Kategorija su ID {categoryId} neegzistuoja.");

    protected ObjectResult AuctionNotFound(int categoryId, int auctionId) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Aukcionas nerastas",
            detail: $"Kategorijoje {categoryId} nėra aukciono su ID {auctionId}.");

    protected ObjectResult BidNotFound(int auctionId, int bidId) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Statymas nerastas",
            detail: $"Aukcione {auctionId} nėra statymo su ID {bidId}.");

    /// <summary>409 – veiksmas prieštarauja esamai duomenų būsenai (dublikatas, susiję įrašai).</summary>
    protected ObjectResult Conflict(string title, string detail) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: title, detail: detail);

    /// <summary>422 – užklausa teisinga, bet pažeidžia verslo taisyklę (per mažas statymas ir pan.).</summary>
    protected ObjectResult Unprocessable(string title, string detail) =>
        Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: title, detail: detail);

    /// <summary>
    /// 403 – naudotojas prisijungęs, bet neturi teisės keisti šio resurso
    /// (pvz., bando redaguoti kito naudotojo aukcioną).
    /// </summary>
    protected ObjectResult Forbidden(string detail) =>
        Problem(statusCode: StatusCodes.Status403Forbidden, title: "Prieiga draudžiama", detail: detail);

    /// <summary>Prisijungusio naudotojo ID (iš JWT žetono "sub" teiginio).</summary>
    protected int CurrentUserId => User.GetUserId();

    /// <summary>Ar naudotojas yra resurso savininkas arba administratorius.</summary>
    protected bool IsOwnerOrAdmin(int ownerId) => ownerId == CurrentUserId || User.IsAdmin();

    protected ObjectResult AuctionNotActive(AuctionStatus status, string action) =>
        Unprocessable(
            status == AuctionStatus.Upcoming ? "Aukcionas dar neprasidėjo" : "Aukcionas pasibaigė",
            status == AuctionStatus.Upcoming
                ? $"{action} galima tik prasidėjus aukcionui."
                : $"{action} negalima – aukcionas jau pasibaigė, rezultatas galutinis.");

    protected static string Money(decimal amount) => amount.ToString("N2", Lithuanian) + " €";

    /// <summary>
    /// Sukuria sąrašo puslapį su navigacijos nuorodomis (self, first, previous, next, last).
    /// Nuorodose išlaikomi visi filtrai iš dabartinės užklausos – keičiasi tik puslapio numeris.
    /// </summary>
    protected PagedResponse<T> Paged<T>(IReadOnlyList<T> items, PagingQuery query, int totalCount, LinkDto? createLink)
    {
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);
        var links = new List<LinkDto> { new("self", PageHref(query.Page, query.PageSize), "GET") };

        if (totalPages > 0)
        {
            links.Add(new("first", PageHref(1, query.PageSize), "GET"));

            if (query.Page > 1)
            {
                links.Add(new("previous", PageHref(Math.Min(query.Page - 1, totalPages), query.PageSize), "GET"));
            }

            if (query.Page < totalPages)
            {
                links.Add(new("next", PageHref(query.Page + 1, query.PageSize), "GET"));
            }

            links.Add(new("last", PageHref(totalPages, query.PageSize), "GET"));
        }

        if (createLink is not null)
        {
            links.Add(createLink);
        }

        return new PagedResponse<T>(items, query.Page, query.PageSize, totalCount, totalPages, links);
    }

    private string PageHref(int page, int pageSize)
    {
        var parameters = Request.Query
            .Where(q => !q.Key.Equals("page", StringComparison.OrdinalIgnoreCase) &&
                        !q.Key.Equals("pageSize", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(q => q.Key, q => (string?)q.Value.ToString());

        parameters["page"] = page.ToString(CultureInfo.InvariantCulture);
        parameters["pageSize"] = pageSize.ToString(CultureInfo.InvariantCulture);

        return QueryHelpers.AddQueryString(Request.Path, parameters);
    }
}
