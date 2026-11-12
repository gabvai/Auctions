using AuctionApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Data;

/// <summary>
/// Pradiniai duomenys. Įrašomi tik tada, kai duomenų bazė dar tuščia.
/// Datos skaičiuojamos nuo užpildymo momento, todėl visada turime ir aktyvių,
/// ir pasibaigusių, ir dar neprasidėjusių aukcionų.
/// </summary>
public static class SeedData
{
    public static void Seed(AuctionDbContext db)
    {
        if (db.Categories.Any())
        {
            return;
        }

        db.Categories.AddRange(BuildCategories(Now()));
        db.SaveChanges();
    }

    public static async Task SeedAsync(AuctionDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Categories.AddRange(BuildCategories(Now()));
        await db.SaveChangesAsync(cancellationToken);
    }

    // Dabartinis UTC laikas, suapvalintas iki minutės
    private static DateTime Now()
    {
        var now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
    }

    private static List<Category> BuildCategories(DateTime now)
    {
        return
        [
            new Category
            {
                Name = "Laikrodžiai ir papuošalai",
                Description = "Mechaniniai ir kvarciniai laikrodžiai, žiedai, apyrankės, auskarai ir kiti papuošalai.",
                CreatedAt = now.AddDays(-60),
                Auctions =
                [
                    CreateAuction(
                        "Rolex Datejust 1978",
                        "Automatinis vyriškas laikrodis, nerūdijantis plienas, 36 mm korpusas. Veikia tiksliai, aptarnautas 2024 m., yra originali dėžutė.",
                        startingPrice: 3500, minIncrement: 100,
                        startsAt: now.AddDays(-5), endsAt: now.AddDays(9), now,
                        ("Tomas K.", 3500), ("Ieva M.", 3650), ("Tomas K.", 3800), ("Darius P.", 4000)),
                    CreateAuction(
                        "Sidabrinė Art Deco apyrankė",
                        "925 prabos sidabro apyrankė su oniksu, apie 1930 m. Ilgis 18 cm, svoris 24 g.",
                        startingPrice: 180, minIncrement: 10,
                        startsAt: now.AddDays(-20), endsAt: now.AddDays(-6), now,
                        ("Rūta S.", 180), ("Mantas J.", 200), ("Rūta S.", 230)),
                ],
            },
            new Category
            {
                Name = "Menas ir antikvariatas",
                Description = "Tapyba, grafika, skulptūros, antikvariniai baldai ir interjero detalės.",
                CreatedAt = now.AddDays(-58),
                Auctions =
                [
                    CreateAuction(
                        "Aliejinis paveikslas „Nemuno slėnis“",
                        "XX a. vidurio peizažas, aliejus ant drobės, 60 × 80 cm, originalus medinis rėmas.",
                        startingPrice: 450, minIncrement: 25,
                        startsAt: now.AddDays(-3), endsAt: now.AddDays(11), now,
                        ("Laura V.", 450), ("Andrius B.", 500)),
                    CreateAuction(
                        "Ąžuolinė komoda, XIX a. pabaiga",
                        "Restauruota keturių stalčių komoda su originaliomis žalvarinėmis rankenėlėmis. Matmenys 110 × 50 × 85 cm.",
                        startingPrice: 600, minIncrement: 50,
                        startsAt: now.AddDays(-25), endsAt: now.AddDays(-10), now,
                        ("Jonas R.", 600), ("Eglė T.", 700), ("Jonas R.", 750), ("Eglė T.", 850)),
                    CreateAuction(
                        "Bronzinė skulptūra „Šokėja“",
                        "Bronzos skulptūra ant marmurinio pagrindo, aukštis 42 cm. Signuota, apie 1960 m.",
                        startingPrice: 900, minIncrement: 50,
                        startsAt: now.AddDays(2), endsAt: now.AddDays(16), now),
                ],
            },
            new Category
            {
                Name = "Kolekcionavimas",
                Description = "Pašto ženklai, monetos, banknotai, atvirukai ir kiti kolekciniai daiktai.",
                CreatedAt = now.AddDays(-55),
                Auctions =
                [
                    CreateAuction(
                        "Lietuvos pašto ženklų rinkinys 1918–1940",
                        "142 ženklai albume, dauguma nenaudoti. Yra retų 1919 m. laidos ženklų.",
                        startingPrice: 250, minIncrement: 10,
                        startsAt: now.AddDays(-2), endsAt: now.AddDays(5), now,
                        ("Paulius G.", 250), ("Simona D.", 270), ("Paulius G.", 300)),
                    CreateAuction(
                        "10 litų sidabrinė moneta (1936 m.)",
                        "Prieškarinė moneta su Vytauto Didžiojo atvaizdu, būklė XF, be valymo žymių.",
                        startingPrice: 120, minIncrement: 5,
                        startsAt: now.AddDays(-15), endsAt: now.AddDays(-1), now,
                        ("Karolis N.", 120), ("Agnė L.", 140)),
                ],
            },
            new Category
            {
                Name = "Elektronika",
                Description = "Retro ir šiuolaikinė elektronika: kompiuteriai, žaidimų konsolės, fotoaparatai, garso technika.",
                CreatedAt = now.AddDays(-50),
                Auctions =
                [
                    CreateAuction(
                        "Nintendo Game Boy (1989) su originalia dėžute",
                        "Pirmosios kartos Game Boy, veikiantis ekranas ir garsas, kartu žaidimas Tetris.",
                        startingPrice: 150, minIncrement: 10,
                        startsAt: now.AddDays(-1), endsAt: now.AddDays(6), now,
                        ("Mantas J.", 150)),
                    CreateAuction(
                        "Fotoaparatas Zenit-E su Helios-44 objektyvu",
                        "Juostinis veidrodinis fotoaparatas, užraktas veikia visais greičiais, objektyvas be įbrėžimų.",
                        startingPrice: 60, minIncrement: 5,
                        startsAt: now.AddDays(-12), endsAt: now.AddDays(-2), now,
                        ("Laura V.", 60), ("Darius P.", 75), ("Laura V.", 90)),
                ],
            },
            new Category
            {
                Name = "Knygos ir rankraščiai",
                Description = "Senos ir retos knygos, pirmieji leidimai, žemėlapiai, rankraščiai ir laiškai.",
                CreatedAt = now.AddDays(-45),
                Auctions =
                [
                    CreateAuction(
                        "Maironio „Pavasario balsai“, 1920 m. leidimas",
                        "Kietais viršeliais, 240 psl., nedideli nusidėvėjimo požymiai, visi puslapiai vietoje.",
                        startingPrice: 200, minIncrement: 10,
                        startsAt: now.AddDays(-4), endsAt: now.AddDays(10), now,
                        ("Ieva M.", 210), ("Andrius B.", 230)),
                    CreateAuction(
                        "Senųjų Lietuvos žemėlapių albumas",
                        "XVI–XIX a. žemėlapių faksimilės, 48 lapai, didelis formatas, 1985 m. leidimas.",
                        startingPrice: 80, minIncrement: 5,
                        startsAt: now.AddDays(-6), endsAt: now.AddDays(20), now),
                ],
            },
            new Category
            {
                Name = "Sportas ir laisvalaikis",
                Description = "Sporto atributika, autografai, kolekcinė apranga ir laisvalaikio reikmenys.",
                CreatedAt = now.AddDays(-40),
                Auctions =
                [
                    CreateAuction(
                        "Krepšinio kamuolys su 1992 m. rinktinės parašais",
                        "Oficialus rungtynių kamuolys su 9 žaidėjų parašais, pridedamas autentiškumo sertifikatas.",
                        startingPrice: 1200, minIncrement: 100,
                        startsAt: now.AddDays(-7), endsAt: now.AddDays(4), now,
                        ("Tomas K.", 1200), ("Karolis N.", 1400), ("Simona D.", 1500)),
                ],
            },
        ];
    }

    /// <summary>
    /// Sukuria aukcioną su statymais. Statymų laikai tolygiai išdėstomi tarp aukciono
    /// pradžios ir pabaigos (arba dabarties, jei aukcionas dar vyksta).
    /// </summary>
    private static Auction CreateAuction(
        string title,
        string description,
        decimal startingPrice,
        decimal minIncrement,
        DateTime startsAt,
        DateTime endsAt,
        DateTime now,
        params (string BidderName, decimal Amount)[] bids)
    {
        var lastBidTime = endsAt < now ? endsAt : now;
        var step = (lastBidTime - startsAt) / (bids.Length + 1);

        return new Auction
        {
            Title = title,
            Description = description,
            StartingPrice = startingPrice,
            MinIncrement = minIncrement,
            StartsAt = startsAt,
            EndsAt = endsAt,
            CreatedAt = startsAt.AddDays(-1),
            Bids = bids
                .Select((bid, index) => new Bid
                {
                    BidderName = bid.BidderName,
                    Amount = bid.Amount,
                    CreatedAt = startsAt + step * (index + 1),
                })
                .ToList(),
        };
    }
}
