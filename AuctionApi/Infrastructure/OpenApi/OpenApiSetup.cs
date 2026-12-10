using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AuctionApi.Infrastructure.OpenApi;

/// <summary>
/// OpenAPI specifikacijos papildymai: aprašymas lietuviškai, atsakymų paaiškinimai,
/// parametrų aprašai ir užklausų / atsakymų pavyzdžiai kiekvienam metodui.
/// Specifikacija pasiekiama /openapi/v1.json, o Swagger UI – /swagger.
/// </summary>
public static class OpenApiSetup
{
    // Pavyzdžiai serializuojami taip pat, kaip ir tikri API atsakymai
    private static readonly JsonSerializerOptions ExampleJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    private static readonly Dictionary<string, string> ResponseDescriptions = new()
    {
        ["200"] = "Sėkminga užklausa.",
        ["201"] = "Resursas sukurtas. Jo adresas grąžinamas Location antraštėje.",
        ["204"] = "Resursas ištrintas. Atsakymas be turinio.",
        ["400"] = "Užklausa sugadinta: neteisingas JSON, tuščias turinys arba netinkamas reikšmės tipas.",
        ["401"] = "Neautentifikuota: nėra žetono, jis neteisingas arba pasibaigęs (prisijungimo metu – neteisingi duomenys).",
        ["403"] = "Prieiga draudžiama: rolė neturi teisės arba resursas priklauso kitam naudotojui.",
        ["404"] = "Resursas nerastas arba nepriklauso nurodytai hierarchijai (kategorija → aukcionas → statymas).",
        ["409"] = "Konfliktas su esamais duomenimis: dublikatas arba susiję įrašai.",
        ["422"] = "Duomenys pažeidžia validacijos arba verslo taisykles.",
    };

    private static readonly Dictionary<string, string> ParameterDescriptions = new()
    {
        ["categoryId"] = "Kategorijos (kėbulo tipo) ID.",
        ["auctionId"] = "Aukciono ID. Aukcionas turi priklausyti nurodytai kategorijai.",
        ["bidId"] = "Statymo ID. Statymas turi priklausyti nurodytam aukcionui.",
        ["page"] = "Puslapio numeris (nuo 1). Numatytasis – 1.",
        ["pageSize"] = "Įrašų skaičius puslapyje (1–50). Numatytasis – 10.",
        ["search"] = "Paieškos tekstas (neatsižvelgiama į didžiąsias / mažąsias raides).",
        ["make"] = "Tiksli automobilio markė, pvz., BMW.",
        ["fuelType"] = "Kuro tipas.",
        ["transmission"] = "Pavarų dėžės tipas.",
        ["status"] = "Aukciono būsena: Upcoming – dar neprasidėję, Active – vykstantys, Ended – pasibaigę.",
        ["minPrice"] = "Mažiausia dabartinė kaina, € (dabartinė kaina = didžiausias statymas arba pradinė kaina).",
        ["maxPrice"] = "Didžiausia dabartinė kaina, €.",
        ["minYear"] = "Pagaminimo metai nuo.",
        ["maxYear"] = "Pagaminimo metai iki.",
        ["maxMileage"] = "Didžiausia rida, km.",
        ["sort"] = "Rikiavimas: endsAt (numatytasis), price, year, mileage, createdAt. Su '-' priekyje – mažėjančiai, pvz., -price.",
        ["minAmount"] = "Mažiausia statymo suma, €.",
        ["maxAmount"] = "Didžiausia statymo suma, €.",
        ["bidderName"] = "Statytojo vardo paieška.",
    };

    public static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo
            {
                Title = "Automobilių aukcionų API",
                Version = "v1",
                Description = """
                    REST API automobilių aukcionams.

                    **Hierarchija:** Kategorija (kėbulo tipas) → Aukcionas (automobilis) → Statymas.
                    Kiekvienas resursas pasiekiamas tik per savo tėvinį resursą, pvz.
                    `/api/categories/1/auctions/1/bids/4`. Jei grandinė neteisinga – grąžinamas 404.

                    **Sąrašai** grąžinami puslapiais (`page`, `pageSize`) ir turi filtrus.
                    **Kiekvienas resursas** turi `links` – nuorodas į galimus tolesnius veiksmus (HATEOAS).

                    **Autentifikacija – JWT.** Prisijunkite `POST /api/auth/login` ir gautą `accessToken`
                    siųskite antraštėje `Authorization: Bearer <žetonas>` (Swagger UI – mygtukas **Authorize**).
                    Žetone saugomas naudotojo ID (`sub`), vardas (`name`) ir **rolė** (`role`).

                    | Rolė | Ką gali |
                    |---|---|
                    | Svečias (be žetono) | Skaityti viską (GET), registruotis, prisijungti |
                    | Member (narys) | Kurti aukcionus ir keisti / trinti **savo**; statyti kitų aukcionuose, didinti / atšaukti **savo** statymus |
                    | Admin | Kurti / keisti / trinti kategorijas; keisti / trinti **bet kurį** aukcioną; atšaukti bet kurį statymą |

                    **Klaidos** grąžinamos `application/problem+json` formatu (RFC 9457):
                    400 – sugadinta užklausa, 401 – neprisijungta, 403 – neleidžiama, 404 – nerasta,
                    409 – konfliktas, 422 – netinkami duomenys.
                    """,
            };

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "JWT žetonas iš POST /api/auth/login (įveskite tik patį žetoną, be žodžio Bearer).",
            };

            document.Tags = new HashSet<OpenApiTag>
            {
                new() { Name = "Autentifikacija", Description = "Registracija, prisijungimas (JWT žetonas) ir prisijungusio naudotojo informacija." },
                new() { Name = "Kategorijos", Description = "Automobilių kategorijos pagal kėbulo tipą (Sedanas, Universalas, ...)." },
                new() { Name = "Aukcionai", Description = "Automobilių aukcionai kategorijoje ir aukciono suvestinė." },
                new() { Name = "Statymai", Description = "Aukciono statymai. Statyti, keisti ir atšaukti galima tik vykstant aukcionui." },
            };

            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, _) =>
        {
            KeepOnlyJsonContent(operation);
            AddSecurity(operation, context);
            DescribeResponses(operation);
            DescribeParameters(operation);

            var key = $"{context.Description.HttpMethod} {context.Description.RelativePath}";
            if (OpenApiExamples.ByOperation.TryGetValue(key, out var examples))
            {
                ApplyExamples(operation, examples);
            }

            return Task.CompletedTask;
        });
    }

    private const string BearerScheme = "Bearer";

    // Metodams su [Authorize] (ir be [AllowAnonymous]) pažymima, kad reikia JWT žetono –
    // Swagger UI prie jų rodo spynelę ir siunčia Authorization antraštę
    private static void AddSecurity(OpenApiOperation operation, OpenApiOperationTransformerContext context)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (!metadata.OfType<IAuthorizeData>().Any() || metadata.OfType<IAllowAnonymous>().Any())
        {
            return;
        }

        var roles = metadata.OfType<IAuthorizeData>()
            .Select(a => a.Roles)
            .FirstOrDefault(r => !string.IsNullOrEmpty(r));

        var who = roles is null ? "bet kuris prisijungęs naudotojas" : $"tik rolė: {roles}";
        operation.Description = $"🔒 Reikia JWT žetono – {who}.";

        operation.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
            },
        ];
    }

    // API grąžina tik JSON, todėl iš aprašo pašaliname text/plain, text/json ir pan.
    private static void KeepOnlyJsonContent(OpenApiOperation operation)
    {
        if (operation.RequestBody?.Content is { } requestContent)
        {
            foreach (var type in requestContent.Keys.Where(t => t != "application/json").ToList())
            {
                requestContent.Remove(type);
            }
        }

        if (operation.Responses is null)
        {
            return;
        }

        foreach (var response in operation.Responses.Values)
        {
            if (response.Content is { } content)
            {
                foreach (var type in content.Keys.Where(t => t is not ("application/json" or "application/problem+json")).ToList())
                {
                    content.Remove(type);
                }
            }
        }
    }

    private static void DescribeResponses(OpenApiOperation operation)
    {
        foreach (var (code, response) in operation.Responses ?? [])
        {
            if (response is OpenApiResponse concrete && ResponseDescriptions.TryGetValue(code, out var text))
            {
                concrete.Description = text;
            }
        }
    }

    private static void DescribeParameters(OpenApiOperation operation)
    {
        foreach (var parameter in operation.Parameters ?? [])
        {
            if (parameter is OpenApiParameter concrete &&
                concrete.Name is not null &&
                ParameterDescriptions.TryGetValue(concrete.Name, out var text))
            {
                concrete.Description = text;
            }
        }
    }

    private static void ApplyExamples(OpenApiOperation operation, OperationExamples examples)
    {
        if (examples.Request.Count > 0 &&
            operation.RequestBody?.Content is { } requestContent &&
            requestContent.TryGetValue("application/json", out var requestMedia))
        {
            requestMedia.Examples = ToOpenApi(examples.Request);
        }

        foreach (var (code, list) in examples.Responses)
        {
            if (operation.Responses is not null &&
                operation.Responses.TryGetValue(code, out var response) &&
                response.Content is { Count: > 0 } content)
            {
                content.First().Value.Examples = ToOpenApi(list);
            }
        }
    }

    private static Dictionary<string, IOpenApiExample> ToOpenApi(IEnumerable<Example> examples) =>
        examples.ToDictionary(
            e => e.Name,
            e => (IOpenApiExample)new OpenApiExample
            {
                Summary = e.Summary,
                Value = JsonSerializer.SerializeToNode(e.Value, e.Value.GetType(), ExampleJson),
            });
}
