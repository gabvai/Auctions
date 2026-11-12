using Microsoft.AspNetCore.Mvc;

namespace AuctionApi.Controllers;

/// <summary>
/// Bendri visų kontrolerių pagalbiniai metodai: vienodo formato klaidų atsakymai (ProblemDetails, RFC 9457).
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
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

    protected ObjectResult Conflict(string title, string detail) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: title, detail: detail);
}
