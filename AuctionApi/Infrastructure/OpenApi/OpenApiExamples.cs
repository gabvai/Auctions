using AuctionApi.Dtos;
using AuctionApi.Models;

namespace AuctionApi.Infrastructure.OpenApi;

/// <summary>Vienas OpenAPI pavyzdys: pavadinimas, trumpas aprašas ir reikšmė (serializuojama į JSON).</summary>
public sealed record Example(string Name, string Summary, object Value);

/// <summary>Vieno API metodo užklausos ir atsakymų pavyzdžiai (atsakymai – pagal HTTP kodą).</summary>
public sealed class OperationExamples
{
    public List<Example> Request { get; init; } = [];

    public Dictionary<string, List<Example>> Responses { get; init; } = [];
}

/// <summary>
/// Užklausų ir atsakymų pavyzdžiai kiekvienam API metodui.
/// Pavyzdžiai sudaromi iš tų pačių DTO klasių ir nuorodų generatoriaus, kuriuos naudoja API,
/// todėl jų forma visada sutampa su tikrais atsakymais.
/// </summary>
public static class OpenApiExamples
{
    private const string TraceId = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00";

    // Datos skaičiuojamos nuo dabar, kad aukciono būsena pavyzdyje būtų teisinga (Active ir pan.)
    private static readonly DateTime Now = new(
        DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.UtcNow.Day, 12, 0, 0, DateTimeKind.Utc);

    // ---------- Klaidų pavyzdžiai ----------

    private static string ProblemType(int status) => status switch
    {
        400 => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        404 => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        409 => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        422 => "https://tools.ietf.org/html/rfc4918#section-11.2",
        _ => "about:blank",
    };

    private static object Problem(int status, string title, string detail) =>
        new { type = ProblemType(status), title, status, detail, traceId = TraceId };

    private static object Validation(int status, Dictionary<string, string[]> errors) => status == 400
        ? new
        {
            type = ProblemType(400),
            title = "Neteisinga užklausa",
            status,
            detail = "Užklausos nepavyko perskaityti. Patikrinkite JSON sintaksę ir laukų tipus.",
            errors,
            traceId = TraceId,
        }
        : new
        {
            type = ProblemType(422),
            title = "Neteisingi duomenys",
            status,
            detail = "Kai kurie laukai neatitinka reikalavimų. Žr. 'errors'.",
            errors,
            traceId = TraceId,
        };

    private static readonly Example BrokenJson = new("broken-json", "Sugadintas JSON",
        Validation(400, new() { ["body"] = ["Užklausos turinys tuščias arba nėra teisingas JSON."] }));

    private static Example WrongType(string field) => new($"wrong-type-{field}", $"Netinkamas lauko „{field}“ tipas",
        Validation(400, new() { [field] = [$"Lauko „{field}“ reikšmė yra netinkamo tipo arba formato."] }));

    private static readonly Example PageSizeTooBig = new("page-size", "Per didelis puslapio dydis (pageSize=51)",
        Validation(422, new() { ["pageSize"] = ["Puslapio dydis turi būti nuo 1 iki 50."] }));

    private static readonly Example CategoryNotFound = new("category-not-found", "Kategorija neegzistuoja",
        Problem(404, "Kategorija nerasta", "Kategorija su ID 99 neegzistuoja."));

    private static readonly Example AuctionNotFound = new("auction-not-found", "Aukciono nėra šioje kategorijoje",
        Problem(404, "Aukcionas nerastas", "Kategorijoje 2 nėra aukciono su ID 1."));

    private static readonly Example BidNotFound = new("bid-not-found", "Statymo nėra šiame aukcione",
        Problem(404, "Statymas nerastas", "Aukcione 2 nėra statymo su ID 1."));

    private static readonly Example AuctionEnded = new("auction-ended", "Aukcionas jau pasibaigęs",
        Problem(422, "Aukcionas pasibaigė", "Statyti negalima – aukcionas jau pasibaigė, rezultatas galutinis."));

    // ---------- Kategorijos ----------

    private static readonly CategoryDto Sedanas = new CategoryDto(
        1, "Sedanas",
        "Keturių durų automobiliai su atskira bagažine. Patogūs kasdienėms kelionėms ir ilgiems atstumams.",
        2, Now.AddDays(-60)) { Links = ApiLinks.ForCategory(1, 2) };

    private static readonly CategoryDto Universalas = new CategoryDto(
        2, "Universalas",
        "Automobiliai su ilgu stogu ir didele bagažine. Tinka šeimoms ir kelionėms su daug bagažo.",
        3, Now.AddDays(-58)) { Links = ApiLinks.ForCategory(2, 3) };

    private static readonly CategoryRequest PikapasRequest = new()
    {
        Name = "Pikapas",
        Description = "Automobiliai su atvira krovinine dėže, dažnai su visų ratų pavara.",
    };

    private static readonly CategoryDto Pikapas = new CategoryDto(
        7, PikapasRequest.Name, PikapasRequest.Description, 0, Now) { Links = ApiLinks.ForCategory(7, 0) };

    // ---------- Aukcionai ----------

    private static readonly AuctionDto Audi = new AuctionDto(
        1, 1, SellerId: 15, SellerName: "greta.p", Title: "Audi A6 45 TDI quattro", Description:
        "Pirmas savininkas Lietuvoje, visa serviso istorija pas oficialų atstovą. Matrix LED žibintai, odinis salonas, šildomos sėdynės.",
        Make: "Audi", Model: "A6", Year: 2020, MileageKm: 118_000, FuelType: FuelType.Diesel,
        Transmission: Transmission.Automatic, EngineCapacity: 3.0m, PowerKw: 170, Color: "Juoda",
        Vin: "WAUZZZF27LN012345", City: "Vilnius",
        StartingPrice: 24_000m, MinIncrement: 250m, CurrentPrice: 25_500m, BidCount: 4,
        StartsAt: Now.AddDays(-5), EndsAt: Now.AddDays(9), CreatedAt: Now.AddDays(-6))
    {
        Links = ApiLinks.ForAuction(1, 1, AuctionStatus.Active),
    };

    private static readonly AuctionRequest FordRequest = new()
    {
        Title = "Ford Ranger 2.0 EcoBlue Wildtrak",
        Description = "Pikapas su keturių ratų pavara, krovinių dėžės dangčiu ir kabliu priekabai.",
        Make = "Ford",
        Model = "Ranger",
        Year = 2021,
        MileageKm = 83_000,
        FuelType = FuelType.Diesel,
        Transmission = Transmission.Automatic,
        EngineCapacity = 2.0m,
        PowerKw = 157,
        Color = "Oranžinė",
        Vin = "WF0RXXTTGRMA12345",
        City = "Alytus",
        StartingPrice = 26_000m,
        MinIncrement = 250m,
        StartsAt = Now,
        EndsAt = Now.AddDays(7),
    };

    private static readonly AuctionDto Ford = new AuctionDto(
        13, 3, 15, "greta.p", FordRequest.Title, FordRequest.Description, "Ford", "Ranger", 2021, 83_000,
        FuelType.Diesel, Transmission.Automatic, 2.0m, 157, "Oranžinė", "WF0RXXTTGRMA12345", "Alytus",
        StartingPrice: 26_000m, MinIncrement: 250m, CurrentPrice: 26_000m, BidCount: 0,
        StartsAt: Now, EndsAt: Now.AddDays(7), CreatedAt: Now)
    {
        Links = ApiLinks.ForAuction(3, 13, AuctionStatus.Active),
    };

    private static readonly Example AuctionValidation = new("validation", "Netinkami automobilio duomenys",
        Validation(422, new()
        {
            ["vin"] = ["VIN turi būti 17 simbolių (raidės ir skaičiai, be I, O, Q)."],
            ["engineCapacity"] = ["Elektromobilis neturi variklio tūrio – palikite lauką tuščią."],
            ["endsAt"] = ["Aukciono pabaiga turi būti vėliau nei pradžia."],
        }));

    private static readonly Example VinConflict = new("vin-taken", "Toks VIN jau naudojamas",
        Problem(409, "VIN jau naudojamas", "Automobilis su VIN WF0RXXTTGRMA12345 jau parduodamas kitame aukcione."));

    // ---------- Statymai ----------

    private static BidDto Bid(int id, decimal amount, int bidderId, string bidder, int daysAgo) =>
        new BidDto(id, 1, amount, bidderId, bidder, Now.AddDays(-daysAgo)) { Links = ApiLinks.ForBid(1, 1, id, AuctionStatus.Active) };

    private static readonly BidDto DariusBid = Bid(4, 25_500m, 4, "darius.p", 1);
    private static readonly BidDto TomasBid = Bid(3, 25_000m, 2, "tomas.k", 2);
    private static readonly BidDto IevaNewBid = Bid(28, 25_750m, 3, "ieva.m", 0);

    private static readonly Example BidTooLow = new("too-low", "Per mažas statymas",
        Problem(422, "Per mažas statymas", "Mažiausia galima suma: 25 750,00 €."));

    // ---------- Autentifikacija ----------

    private static readonly Example NoToken = new("no-token", "Nėra žetono arba jis neteisingas",
        Problem(401, "Neautentifikuota", "Šiam veiksmui reikia prisijungti. Siųskite antraštę Authorization: Bearer <žetonas>."));

    // ---------- Sąrašų puslapiai ----------

    private static List<LinkDto> PageLinks(string path, int page, int pageSize, int totalPages, string? createHref)
    {
        string Href(int p) => $"{path}?page={p}&pageSize={pageSize}";

        var links = new List<LinkDto> { new("self", Href(page), "GET"), new("first", Href(1), "GET") };
        if (page > 1) links.Add(new("previous", Href(page - 1), "GET"));
        if (page < totalPages) links.Add(new("next", Href(page + 1), "GET"));
        links.Add(new("last", Href(totalPages), "GET"));
        if (createHref is not null) links.Add(new("create", createHref, "POST"));
        return links;
    }

    // ---------- Visi metodai ----------

    public static readonly Dictionary<string, OperationExamples> ByOperation = new()
    {
        // ===== Autentifikacija =====

        ["POST api/auth/register"] = new()
        {
            Request = [new("register", "Naujas naudotojas", new RegisterRequest
            {
                UserName = "jurgis.b",
                Email = "jurgis.b@pastas.lt",
                Password = "Slaptas123",
            })],
            Responses =
            {
                ["201"] = [new("created", "Užregistruotas (rolė visada Member)",
                    new UserDto(17, "jurgis.b", "jurgis.b@pastas.lt", UserRole.Member, Now))],
                ["409"] = [new("taken", "Vardas užimtas",
                    Problem(409, "Vardas užimtas", "Naudotojas „jurgis.b“ jau egzistuoja."))],
                ["422"] = [new("validation", "Netinkami laukai", Validation(422, new()
                {
                    ["email"] = ["Neteisingas el. pašto adresas."],
                    ["password"] = ["Slaptažodis turi būti nuo 8 iki 100 simbolių."],
                }))],
            },
        },
        ["POST api/auth/login"] = new()
        {
            Request =
            [
                new("member", "Narys (statytojas)", new LoginRequest { UserName = "ieva.m", Password = "Narys123!" }),
                new("admin", "Administratorius", new LoginRequest { UserName = "admin", Password = "Admin123!" }),
            ],
            Responses =
            {
                ["200"] = [new("token", "Prisijungta – žetone saugoma rolė (role: Member)", new TokenResponse(
                    "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIzIiwibmFtZSI6ImlldmEubSIsInJvbGUiOiJNZW1iZXIifQ.…",
                    "Bearer", Now.AddHours(1), new UserDto(3, "ieva.m", "ieva.m@aukcionai.lt", UserRole.Member, Now.AddDays(-90))))],
                ["401"] = [new("wrong", "Neteisingas vardas arba slaptažodis",
                    Problem(401, "Neteisingi prisijungimo duomenys", "Neteisingas naudotojo vardas arba slaptažodis."))],
            },
        },
        ["GET api/auth/me"] = new()
        {
            Responses =
            {
                ["200"] = [new("me", "Prisijungęs naudotojas", new UserDto(3, "ieva.m", "ieva.m@aukcionai.lt", UserRole.Member, Now.AddDays(-90)))],
                ["401"] = [NoToken],
            },
        },

        // ===== Kategorijos =====

        ["GET api/categories"] = new()
        {
            Responses =
            {
                ["200"] = [new("page", "Pirmas puslapis (po 2 kategorijas)",
                    new PagedResponse<CategoryDto>([Sedanas, Universalas], 1, 2, 6, 3,
                        PageLinks("/api/categories", 1, 2, 3, "/api/categories")))],
                ["400"] = [WrongType("page")],
                ["422"] = [PageSizeTooBig],
            },
        },
        ["GET api/categories/{categoryId}"] = new()
        {
            Responses =
            {
                ["200"] = [new("category", "Kategorija su 2 aukcionais (todėl be delete nuorodos)", Sedanas)],
                ["404"] = [CategoryNotFound],
            },
        },
        ["POST api/categories"] = new()
        {
            Request = [new("pikapas", "Nauja kategorija", PikapasRequest)],
            Responses =
            {
                ["201"] = [new("created", "Kategorija sukurta", Pikapas)],
                ["400"] = [BrokenJson],
                ["409"] = [new("duplicate", "Toks pavadinimas jau yra",
                    Problem(409, "Kategorija jau egzistuoja", "Kategorija pavadinimu „sedanas“ jau yra."))],
                ["422"] = [new("validation", "Tušti laukai", Validation(422, new()
                {
                    ["name"] = ["Pavadinimas privalomas.", "Pavadinimas turi būti nuo 2 iki 100 simbolių."],
                    ["description"] = ["Aprašymas turi būti nuo 10 iki 1000 simbolių."],
                }))],
            },
        },
        ["PUT api/categories/{categoryId}"] = new()
        {
            Request = [new("update", "Atnaujinta kategorija", new CategoryRequest
            {
                Name = "Pikapai",
                Description = "Automobiliai su atvira krovinine dėže ir visų ratų pavara.",
            })],
            Responses =
            {
                ["200"] = [new("updated", "Kategorija atnaujinta",
                    Pikapas with { Name = "Pikapai", Description = "Automobiliai su atvira krovinine dėže ir visų ratų pavara." })],
                ["400"] = [BrokenJson],
                ["404"] = [CategoryNotFound],
                ["409"] = [new("duplicate", "Toks pavadinimas jau yra",
                    Problem(409, "Kategorija jau egzistuoja", "Kategorija pavadinimu „Sedanas“ jau yra."))],
                ["422"] = [new("validation", "Per trumpas aprašymas", Validation(422, new()
                {
                    ["description"] = ["Aprašymas turi būti nuo 10 iki 1000 simbolių."],
                }))],
            },
        },
        ["DELETE api/categories/{categoryId}"] = new()
        {
            Responses =
            {
                ["404"] = [CategoryNotFound],
                ["409"] = [new("has-auctions", "Kategorijoje yra aukcionų",
                    Problem(409, "Kategorijos ištrinti negalima", "Kategorijoje yra aukcionų (iš viso: 2). Pirmiausia juos ištrinkite."))],
            },
        },

        // ===== Aukcionai =====

        ["GET api/categories/{categoryId}/auctions"] = new()
        {
            Responses =
            {
                ["200"] = [new("page", "Aktyvūs dyzeliniai sedanai (?status=Active&fuelType=Diesel&pageSize=1)",
                    new PagedResponse<AuctionDto>([Audi], 1, 1, 1, 1,
                        PageLinks("/api/categories/1/auctions", 1, 1, 1, "/api/categories/1/auctions")))],
                ["400"] = [new("wrong-status", "Neegzistuojanti būsena (?status=Parduota)",
                    Validation(400, new() { ["status"] = ["Lauko „status“ reikšmė yra netinkamo tipo arba formato."] }))],
                ["404"] = [CategoryNotFound],
                ["422"] = [new("price-range", "minPrice didesnė už maxPrice",
                    Validation(422, new() { ["minPrice"] = ["minPrice negali būti didesnė už maxPrice."] })),
                    PageSizeTooBig],
            },
        },
        ["GET api/categories/{categoryId}/auctions/{auctionId}"] = new()
        {
            Responses =
            {
                ["200"] = [new("active", "Vykstantis aukcionas (su place-bid nuoroda)", Audi)],
                ["404"] = [AuctionNotFound],
            },
        },
        ["GET api/categories/{categoryId}/auctions/{auctionId}/summary"] = new()
        {
            Responses =
            {
                ["200"] = [new("summary", "Vykstančio aukciono suvestinė", new AuctionSummaryDto(
                    Auction: Audi,
                    Category: new CategoryReferenceDto(1, "Sedanas", [new LinkDto("self", ApiLinks.Category(1), "GET")]),
                    CurrentPrice: 25_500m,
                    NextMinimumBid: 25_750m,
                    BidCount: 4,
                    UniqueBidders: 3,
                    LeadingBid: DariusBid,
                    Winner: null,
                    TimeRemaining: "Liko 8 d. 23 val. 15 min.",
                    RecentBids: [DariusBid, TomasBid],
                    Links: ApiLinks.ForSummary(1, 1, AuctionStatus.Active)))],
                ["404"] = [AuctionNotFound],
            },
        },
        ["POST api/categories/{categoryId}/auctions"] = new()
        {
            Request = [new("ford", "Naujas automobilio aukcionas", FordRequest)],
            Responses =
            {
                ["201"] = [new("created", "Aukcionas sukurtas", Ford)],
                ["400"] = [WrongType("year"), BrokenJson],
                ["404"] = [CategoryNotFound],
                ["409"] = [VinConflict],
                ["422"] = [AuctionValidation],
            },
        },
        ["PUT api/categories/{categoryId}/auctions/{auctionId}"] = new()
        {
            Request = [new("ford", "Pakeista rida ir aprašymas", new AuctionRequest
            {
                Title = FordRequest.Title,
                Description = "Pikapas su keturių ratų pavara, krovinių dėžės dangčiu, kabliu priekabai ir žieminėmis padangomis.",
                Make = FordRequest.Make,
                Model = FordRequest.Model,
                Year = FordRequest.Year,
                MileageKm = 84_500,
                FuelType = FordRequest.FuelType,
                Transmission = FordRequest.Transmission,
                EngineCapacity = FordRequest.EngineCapacity,
                PowerKw = FordRequest.PowerKw,
                Color = FordRequest.Color,
                Vin = FordRequest.Vin,
                City = FordRequest.City,
                StartingPrice = FordRequest.StartingPrice,
                MinIncrement = FordRequest.MinIncrement,
                StartsAt = FordRequest.StartsAt,
                EndsAt = FordRequest.EndsAt,
            })],
            Responses =
            {
                ["200"] = [new("updated", "Aukcionas atnaujintas", Ford with
                {
                    MileageKm = 84_500,
                    Description = "Pikapas su keturių ratų pavara, krovinių dėžės dangčiu, kabliu priekabai ir žieminėmis padangomis.",
                })],
                ["400"] = [BrokenJson],
                ["404"] = [AuctionNotFound],
                ["409"] = [VinConflict],
                ["422"] = [
                    AuctionValidation,
                    new("ended", "Pasibaigusio aukciono keisti negalima",
                        Problem(422, "Aukcionas pasibaigė", "Pasibaigusio aukciono redaguoti negalima – rezultatas galutinis.")),
                    new("has-bids", "Esant statymams kainos keisti negalima",
                        Problem(422, "Kainodaros keisti negalima", "Aukcione jau yra statymų, todėl pradinės kainos ir minimalaus žingsnio keisti negalima.")),
                ],
            },
        },
        ["DELETE api/categories/{categoryId}/auctions/{auctionId}"] = new()
        {
            Responses = { ["404"] = [AuctionNotFound] },
        },

        // ===== Statymai =====

        ["GET api/categories/{categoryId}/auctions/{auctionId}/bids"] = new()
        {
            Responses =
            {
                ["200"] = [new("page", "Pirmas puslapis (didžiausi statymai pirmi)",
                    new PagedResponse<BidDto>([DariusBid, TomasBid], 1, 2, 4, 2,
                        PageLinks("/api/categories/1/auctions/1/bids", 1, 2, 2, "/api/categories/1/auctions/1/bids")))],
                ["400"] = [WrongType("minAmount")],
                ["404"] = [AuctionNotFound],
                ["422"] = [new("amount-range", "minAmount didesnė už maxAmount",
                    Validation(422, new() { ["minAmount"] = ["minAmount negali būti didesnė už maxAmount."] }))],
            },
        },
        ["GET api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}"] = new()
        {
            Responses =
            {
                ["200"] = [new("bid", "Statymas vykstančiame aukcione", DariusBid)],
                ["404"] = [BidNotFound],
            },
        },
        ["POST api/categories/{categoryId}/auctions/{auctionId}/bids"] = new()
        {
            Request = [new("bid", "Naujas statymas (dabartinė kaina 25 500 €, žingsnis 250 €)",
                new CreateBidRequest { Amount = 25_750m })],
            Responses =
            {
                ["201"] = [new("created", "Statymas priimtas", IevaNewBid)],
                ["400"] = [WrongType("amount")],
                ["404"] = [AuctionNotFound],
                ["422"] = [
                    BidTooLow,
                    new("already-leading", "Pirmaujantis statytojas perstato save",
                        Problem(422, "Jūs jau pirmaujate", "Jūs jau turite didžiausią statymą (25 500,00 €). Padidinkite esamą statymą (PUT).")),
                    AuctionEnded,
                    new("upcoming", "Aukcionas dar neprasidėjęs",
                        Problem(422, "Aukcionas dar neprasidėjo", "Statyti galima tik prasidėjus aukcionui.")),
                    new("validation", "Netinkami laukai", Validation(422, new()
                    {
                        ["amount"] = ["Suma turi būti nuo 1 iki 100 000 000 €."],
                    })),
                ],
            },
        },
        ["PUT api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}"] = new()
        {
            Request = [new("raise", "Padidinti statymą", new UpdateBidRequest { Amount = 26_000m })],
            Responses =
            {
                ["200"] = [new("updated", "Statymas padidintas", DariusBid with { Amount = 26_000m })],
                ["400"] = [WrongType("amount")],
                ["404"] = [BidNotFound],
                ["422"] = [
                    new("not-higher", "Nauja suma ne didesnė už esamą",
                        Problem(422, "Statymą galima tik padidinti", "Dabartinis statymas yra 25 500,00 €. Nauja suma turi būti didesnė.")),
                    new("too-low", "Per mažas padidinimas",
                        Problem(422, "Per mažas statymas", "Mažiausia galima suma: 25 750,00 €.")),
                    AuctionEnded with { Value = Problem(422, "Aukcionas pasibaigė", "Keisti statymą negalima – aukcionas jau pasibaigė, rezultatas galutinis.") },
                ],
            },
        },
        ["DELETE api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}"] = new()
        {
            Responses =
            {
                ["404"] = [BidNotFound],
                ["422"] = [AuctionEnded with { Value = Problem(422, "Aukcionas pasibaigė", "Atšaukti statymą negalima – aukcionas jau pasibaigė, rezultatas galutinis.") }],
            },
        },
    };
}
