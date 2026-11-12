using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace AuctionApi.Infrastructure;

/// <summary>
/// Nusprendžia, kokį kodą grąžinti, kai užklausos duomenys netinka:
///  • 400 Bad Request – užklausa sugadinta: neteisingas JSON, tuščias turinys, netinkamas lauko tipas
///    (pvz., "year": "abc" arba ?page=abc). Serveris net negali perskaityti, ko norima.
///  • 422 Unprocessable Entity – JSON teisingas, bet reikšmės pažeidžia taisykles
///    (pvz., tuščias pavadinimas, neigiama kaina, neteisingas VIN).
/// </summary>
public static class ValidationResponses
{
    // Žymė, kuria pažymime URL parametrų formato klaidas (pvz., ?page=abc), kad jas atskirtume nuo validacijos
    private const string FormatErrorMarker = "Netinkamas formatas:";

    /// <summary>
    /// Lietuviški pranešimai, kai URL parametro reikšmės nepavyksta paversti reikiamu tipu.
    /// </summary>
    public static void ConfigureMessages(DefaultModelBindingMessageProvider messages)
    {
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"{FormatErrorMarker} „{value}“ netinka laukui „{field}“.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"{FormatErrorMarker} „{value}“.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"{FormatErrorMarker} lauko „{field}“ reikšmė.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => $"{FormatErrorMarker} reikšmė.");
        messages.SetValueMustBeANumberAccessor(field => $"{FormatErrorMarker} „{field}“ turi būti skaičius.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => $"{FormatErrorMarker} reikšmė turi būti skaičius.");
    }

    public static IActionResult Create(ActionContext context)
    {
        var problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();

        // Skaitymo (formato) klaidos:
        //  • JSON turinyje – System.Text.Json žymi raktais, prasidedančiais "$" (pvz., "$.year"), tuščias turinys – tuščiu raktu;
        //  • URL parametruose (pvz., ?page=abc) – pranešimas su mūsų žyme.
        var parsingErrors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0 &&
                (entry.Key == string.Empty ||
                 entry.Key.StartsWith('$') ||
                 entry.Value.Errors.Any(e => e.ErrorMessage.StartsWith(FormatErrorMarker))))
            .ToList();

        if (parsingErrors.Count > 0)
        {
            var errors = new ModelStateDictionary();
            foreach (var (key, _) in parsingErrors)
            {
                var field = key.TrimStart('$', '.');
                errors.AddModelError(
                    field == string.Empty ? "body" : field,
                    field == string.Empty
                        ? "Užklausos turinys tuščias arba nėra teisingas JSON."
                        : $"Lauko „{field}“ reikšmė yra netinkamo tipo arba formato.");
            }

            var badRequest = problemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext,
                errors,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Neteisinga užklausa",
                detail: "Užklausos nepavyko perskaityti. Patikrinkite JSON sintaksę ir laukų tipus.");

            return new BadRequestObjectResult(badRequest) { ContentTypes = { "application/problem+json" } };
        }

        var unprocessable = problemDetailsFactory.CreateValidationProblemDetails(
            context.HttpContext,
            context.ModelState,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: "Neteisingi duomenys",
            detail: "Kai kurie laukai neatitinka reikalavimų. Žr. 'errors'.");

        return new UnprocessableEntityObjectResult(unprocessable) { ContentTypes = { "application/problem+json" } };
    }
}
