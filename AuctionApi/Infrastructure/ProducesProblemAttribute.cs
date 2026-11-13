using Microsoft.AspNetCore.Mvc;

namespace AuctionApi.Infrastructure;

/// <summary>
/// OpenAPI aprašui: metodas gali grąžinti klaidą ProblemDetails formatu (application/problem+json).
/// Naudojama 404 ir 409 atsakymams.
/// </summary>
public sealed class ProducesProblemAttribute(int statusCode)
    : ProducesResponseTypeAttribute(typeof(ProblemDetails), statusCode, "application/problem+json");

/// <summary>
/// OpenAPI aprašui: metodas gali grąžinti klaidą su laukų sąrašu (ValidationProblemDetails).
/// Naudojama 400 ir 422 atsakymams.
/// </summary>
public sealed class ProducesValidationProblemAttribute(int statusCode)
    : ProducesResponseTypeAttribute(typeof(ValidationProblemDetails), statusCode, "application/problem+json");
