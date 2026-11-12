using System.Globalization;
using AuctionApi.Models;
using Microsoft.AspNetCore.Mvc;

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

    protected ObjectResult AuctionNotActive(AuctionStatus status, string action) =>
        Unprocessable(
            status == AuctionStatus.Upcoming ? "Aukcionas dar neprasidėjo" : "Aukcionas pasibaigė",
            status == AuctionStatus.Upcoming
                ? $"{action} galima tik prasidėjus aukcionui."
                : $"{action} negalima – aukcionas jau pasibaigė, rezultatas galutinis.");

    protected static string Money(decimal amount) => amount.ToString("N2", Lithuanian) + " €";
}
