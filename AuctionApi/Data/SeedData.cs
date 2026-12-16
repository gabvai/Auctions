using AuctionApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Data;

/// <summary>
/// Pradiniai duomenys: naudotojai, automobilių kategorijos (kėbulo tipai), aukcionai ir statymai.
/// Įrašomi tik tada, kai duomenų bazėje dar nėra naudotojų.
///
/// Prisijungimai demonstracijai:
///  • admin / Admin123!            – administratorius
///  • greta.p, vytautas.a          – pardavėjai (nariai), Narys123!
///  • tomas.k, ieva.m, darius.p ... – statytojai (nariai), Narys123!
/// Datos skaičiuojamos nuo užpildymo momento, todėl visada turime ir aktyvių,
/// ir pasibaigusių, ir dar neprasidėjusių aukcionų.
/// </summary>
public static class SeedData
{
    // Numatytieji slaptažodžiai – tik kūrimo aplinkai (jie viešai aprašyti README)
    public const string DefaultAdminPassword = "Admin123!";
    public const string DefaultMemberPassword = "Narys123!";

    public static string AdminPassword { get; private set; } = DefaultAdminPassword;
    public static string MemberPassword { get; private set; } = DefaultMemberPassword;

    /// <summary>
    /// Pradinių naudotojų slaptažodžiai iš konfigūracijos (Seed:AdminPassword, Seed:MemberPassword).
    /// Ne kūrimo aplinkoje jie privalomi ir negali sutapti su numatytaisiais – kitaip programa nepasileidžia.
    /// </summary>
    public static void ConfigurePasswords(IConfiguration configuration, IHostEnvironment environment)
    {
        var admin = configuration["Seed:AdminPassword"];
        var member = configuration["Seed:MemberPassword"];

        if (!environment.IsDevelopment())
        {
            if (string.IsNullOrWhiteSpace(admin) || string.IsNullOrWhiteSpace(member) ||
                admin == DefaultAdminPassword || member == DefaultMemberPassword)
            {
                throw new InvalidOperationException(
                    "Nustatykite saugius Seed__AdminPassword ir Seed__MemberPassword aplinkos kintamuosius.");
            }
        }

        AdminPassword = string.IsNullOrWhiteSpace(admin) ? DefaultAdminPassword : admin;
        MemberPassword = string.IsNullOrWhiteSpace(member) ? DefaultMemberPassword : member;
    }

    // Pardavėjai – jiems priskiriami pradiniai aukcionai (pakaitomis)
    private static readonly string[] SellerNames = ["Greta P.", "Vytautas A."];

    public static void Seed(AuctionDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        AddAll(db, Now());
        db.SaveChanges();
    }

    public static async Task SeedAsync(AuctionDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        AddAll(db, Now());
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Prideda naudotojus, kategorijas, aukcionus ir statymus.
    /// Aukcionų pardavėjai ir statytojai susiejami per navigacines savybes (Seller, User).
    /// </summary>
    private static void AddAll(AuctionDbContext db, DateTime now)
    {
        var hasher = new PasswordHasher<User>();
        var users = new Dictionary<string, User>();

        // Naudotojas pagal vardą seed duomenyse, pvz., "Tomas K." → tomas.k (sukuriamas vieną kartą)
        User GetUser(string displayName)
        {
            if (!users.TryGetValue(displayName, out var user))
            {
                var userName = ToUserName(displayName);
                user = new User
                {
                    UserName = userName,
                    Email = $"{userName}@aukcionai.lt",
                    PasswordHash = string.Empty,
                    Role = UserRole.Member,
                    CreatedAt = now.AddDays(-90),
                };
                user.PasswordHash = hasher.HashPassword(user, MemberPassword);
                users[displayName] = user;
            }

            return user;
        }

        var admin = new User
        {
            UserName = "admin",
            Email = "admin@aukcionai.lt",
            PasswordHash = string.Empty,
            Role = UserRole.Admin,
            CreatedAt = now.AddDays(-90),
        };
        admin.PasswordHash = hasher.HashPassword(admin, AdminPassword);

        var categories = BuildCategories(now, GetUser);

        // Pardavėjai priskiriami pakaitomis
        var auctionIndex = 0;
        foreach (var auction in categories.SelectMany(c => c.Auctions))
        {
            auction.Seller = GetUser(SellerNames[auctionIndex++ % SellerNames.Length]);
        }

        db.Users.Add(admin);
        db.Users.AddRange(users.Values);
        db.Categories.AddRange(categories);
    }

    // "Rūta S." → "ruta.s"
    private static string ToUserName(string displayName)
    {
        var map = new Dictionary<char, string>
        {
            ['ą'] = "a", ['č'] = "c", ['ę'] = "e", ['ė'] = "e", ['į'] = "i",
            ['š'] = "s", ['ų'] = "u", ['ū'] = "u", ['ž'] = "z",
        };

        var lower = displayName.ToLowerInvariant().Replace(". ", ".").Replace(" ", ".").TrimEnd('.');
        return string.Concat(lower.Select(ch => map.TryGetValue(ch, out var latin) ? latin : ch.ToString()));
    }

    // Dabartinis UTC laikas, suapvalintas iki minutės
    private static DateTime Now()
    {
        var now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
    }

    private static List<Category> BuildCategories(DateTime now, Func<string, User> user)
    {
        return
        [
            new Category
            {
                Name = "Sedanas",
                Description = "Keturių durų automobiliai su atskira bagažine. Patogūs kasdienėms kelionėms ir ilgiems atstumams.",
                CreatedAt = now.AddDays(-60),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "Audi A6 45 TDI quattro",
                        "Pirmas savininkas Lietuvoje, visa serviso istorija pas oficialų atstovą. Matrix LED žibintai, odinis salonas, šildomos sėdynės.",
                        new CarInfo("Audi", "A6", 2020, 118_000, FuelType.Diesel, Transmission.Automatic, 3.0m, 170, "Juoda", "WAUZZZF27LN012345", "Vilnius"),
                        startingPrice: 24_000, minIncrement: 250,
                        startsAt: now.AddDays(-5), endsAt: now.AddDays(9), now,
                        ("Tomas K.", 24_000), ("Ieva M.", 24_500), ("Tomas K.", 25_000), ("Darius P.", 25_500)),
                    CreateAuction(
                        user,
                        "Toyota Corolla 1.8 Hybrid",
                        "Ekonomiškas hibridas, vidutinės sąnaudos 4,3 l/100 km. Garantinis aptarnavimas atliktas laiku, be eismo įvykių.",
                        new CarInfo("Toyota", "Corolla", 2021, 64_000, FuelType.Hybrid, Transmission.Automatic, 1.8m, 90, "Balta", "SB1Z93BE10E214587", "Kaunas"),
                        startingPrice: 15_500, minIncrement: 100,
                        startsAt: now.AddDays(-20), endsAt: now.AddDays(-6), now,
                        ("Rūta S.", 15_500), ("Mantas J.", 15_700), ("Rūta S.", 16_000)),
                ],
            },
            new Category
            {
                Name = "Universalas",
                Description = "Automobiliai su ilgu stogu ir didele bagažine. Tinka šeimoms ir kelionėms su daug bagažo.",
                CreatedAt = now.AddDays(-58),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "BMW 320d Touring M Sport",
                        "M Sport paketas, panoraminis stoglangis, adaptyvi pakaba. Neseniai pakeisti stabdžių diskai ir trinkelės.",
                        new CarInfo("BMW", "320d Touring", 2019, 142_000, FuelType.Diesel, Transmission.Automatic, 2.0m, 140, "Mėlyna", "WBA8J51040A385216", "Klaipėda"),
                        startingPrice: 14_000, minIncrement: 250,
                        startsAt: now.AddDays(-3), endsAt: now.AddDays(11), now,
                        ("Laura V.", 14_000), ("Andrius B.", 14_500)),
                    CreateAuction(
                        user,
                        "Volkswagen Passat Variant 2.0 TDI",
                        "DSG pavarų dėžė, adaptyvi kruizo kontrolė, kablys priekabai. Techninė apžiūra galioja iki 2027 m.",
                        new CarInfo("Volkswagen", "Passat Variant", 2018, 189_000, FuelType.Diesel, Transmission.Automatic, 2.0m, 110, "Pilka", "WVWZZZ3CZJE098734", "Šiauliai"),
                        startingPrice: 9_500, minIncrement: 100,
                        startsAt: now.AddDays(-25), endsAt: now.AddDays(-10), now,
                        ("Jonas R.", 9_500), ("Eglė T.", 9_700), ("Jonas R.", 9_800), ("Eglė T.", 10_100)),
                    CreateAuction(
                        user,
                        "Škoda Superb Combi 2.0 TSI 4x4",
                        "Laurin & Klement komplektacija, keturių ratų pavara, Canton garso sistema. Dar galioja gamintojo garantija.",
                        new CarInfo("Škoda", "Superb Combi", 2022, 48_000, FuelType.Petrol, Transmission.Automatic, 2.0m, 200, "Žalia", "TMBLJ9NP4N7051862", "Vilnius"),
                        startingPrice: 27_000, minIncrement: 250,
                        startsAt: now.AddDays(2), endsAt: now.AddDays(16), now),
                ],
            },
            new Category
            {
                Name = "Visureigis",
                Description = "SUV ir krosoveriai su aukštesne prošvaise. Dažnai su visų ratų pavara, tinka blogesniems keliams.",
                CreatedAt = now.AddDays(-55),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "Volvo XC60 T6 Recharge",
                        "Įkraunamas hibridas, elektra nuvažiuoja apie 50 km. Pilot Assist, 360° kamera, Harman Kardon garso sistema.",
                        new CarInfo("Volvo", "XC60", 2021, 72_000, FuelType.PluginHybrid, Transmission.Automatic, 2.0m, 250, "Sidabrinė", "YV1UZA8V1M1774520", "Vilnius"),
                        startingPrice: 32_000, minIncrement: 500,
                        startsAt: now.AddDays(-2), endsAt: now.AddDays(5), now,
                        ("Paulius G.", 32_000), ("Simona D.", 32_500), ("Paulius G.", 33_500)),
                    CreateAuction(
                        user,
                        "Toyota RAV4 2.5 Hybrid AWD",
                        "Visų ratų pavara, žieminių ir vasarinių padangų komplektai. Aptarnauta pas oficialų atstovą.",
                        new CarInfo("Toyota", "RAV4", 2020, 98_000, FuelType.Hybrid, Transmission.Automatic, 2.5m, 160, "Raudona", "JTMW43FV40D063918", "Panevėžys"),
                        startingPrice: 22_000, minIncrement: 250,
                        startsAt: now.AddDays(-15), endsAt: now.AddDays(-1), now,
                        ("Karolis N.", 22_000), ("Agnė L.", 22_500)),
                ],
            },
            new Category
            {
                Name = "Hečbekas",
                Description = "Kompaktiški automobiliai su galiniu atveriamu dangčiu. Patogūs mieste, lengva rasti vietą parkavimui.",
                CreatedAt = now.AddDays(-50),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "Volkswagen Golf 1.5 TSI",
                        "Mechaninė pavarų dėžė, skaitmeninis prietaisų skydelis, Apple CarPlay. Nerūkyta, garažuota.",
                        new CarInfo("Volkswagen", "Golf", 2020, 76_000, FuelType.Petrol, Transmission.Manual, 1.5m, 96, "Balta", "WVWZZZCDZLW126475", "Kaunas"),
                        startingPrice: 13_000, minIncrement: 100,
                        startsAt: now.AddDays(-1), endsAt: now.AddDays(6), now,
                        ("Mantas J.", 13_000)),
                    CreateAuction(
                        user,
                        "Renault Zoe R135",
                        "Elektromobilis, nuosava baterija (ne nuoma), realus nuvažiuojamas atstumas apie 300 km. Šilumos siurblys.",
                        new CarInfo("Renault", "Zoe", 2021, 41_000, FuelType.Electric, Transmission.Automatic, null, 100, "Mėlyna", "VF1AG000X66513024", "Vilnius"),
                        startingPrice: 11_000, minIncrement: 100,
                        startsAt: now.AddDays(-12), endsAt: now.AddDays(-2), now,
                        ("Laura V.", 11_000), ("Darius P.", 11_200), ("Laura V.", 11_400)),
                ],
            },
            new Category
            {
                Name = "Kupė ir kabrioletas",
                Description = "Dviejų durų sportiški automobiliai ir automobiliai su nuimamu stogu.",
                CreatedAt = now.AddDays(-45),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "Mazda MX-5 2.0 Skyactiv-G",
                        "Minkštas stogas, mechaninė pavarų dėžė, sportinė išmetimo sistema. Žiemą laikytas garaže.",
                        new CarInfo("Mazda", "MX-5", 2019, 52_000, FuelType.Petrol, Transmission.Manual, 2.0m, 135, "Raudona", "JMZND6A60K0301457", "Klaipėda"),
                        startingPrice: 17_000, minIncrement: 250,
                        startsAt: now.AddDays(-4), endsAt: now.AddDays(10), now,
                        ("Ieva M.", 17_250), ("Andrius B.", 17_500)),
                    CreateAuction(
                        user,
                        "BMW 430i Coupe",
                        "M Sport paketas, adaptyvūs LED žibintai, Harman Kardon garso sistema. Du raktų komplektai.",
                        new CarInfo("BMW", "430i Coupe", 2018, 96_000, FuelType.Petrol, Transmission.Automatic, 2.0m, 185, "Juoda", "WBA4R71030AF92635", "Vilnius"),
                        startingPrice: 21_000, minIncrement: 250,
                        startsAt: now.AddDays(-6), endsAt: now.AddDays(20), now),
                ],
            },
            new Category
            {
                Name = "Mikroautobusas",
                Description = "Vienatūriai ir mikroautobusai keleiviams ar kroviniams vežti.",
                CreatedAt = now.AddDays(-40),
                Auctions =
                [
                    CreateAuction(
                        user,
                        "Volkswagen Transporter T6 2.0 TDI",
                        "Krovininis variantas, ilga bazė, pertvara su langu. Reguliariai aptarnautas, tinka verslui.",
                        new CarInfo("Volkswagen", "Transporter T6", 2019, 165_000, FuelType.Diesel, Transmission.Manual, 2.0m, 110, "Balta", "WV1ZZZ7HZKH148203", "Kaunas"),
                        startingPrice: 18_000, minIncrement: 250,
                        startsAt: now.AddDays(-7), endsAt: now.AddDays(4), now,
                        ("Tomas K.", 18_000), ("Karolis N.", 18_500), ("Simona D.", 18_750)),
                ],
            },
        ];
    }

    /// <summary>Automobilio techniniai duomenys (tik seed duomenims patogiau surašyti).</summary>
    private record CarInfo(
        string Make,
        string Model,
        int Year,
        int MileageKm,
        FuelType FuelType,
        Transmission Transmission,
        decimal? EngineCapacity,
        int PowerKw,
        string Color,
        string Vin,
        string City);

    /// <summary>
    /// Sukuria aukcioną su statymais. Statymų laikai tolygiai išdėstomi tarp aukciono
    /// pradžios ir pabaigos (arba dabarties, jei aukcionas dar vyksta).
    /// </summary>
    private static Auction CreateAuction(
        Func<string, User> user,
        string title,
        string description,
        CarInfo car,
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
            Make = car.Make,
            Model = car.Model,
            Year = car.Year,
            MileageKm = car.MileageKm,
            FuelType = car.FuelType,
            Transmission = car.Transmission,
            EngineCapacity = car.EngineCapacity,
            PowerKw = car.PowerKw,
            Color = car.Color,
            Vin = car.Vin,
            City = car.City,
            StartingPrice = startingPrice,
            MinIncrement = minIncrement,
            StartsAt = startsAt,
            EndsAt = endsAt,
            CreatedAt = startsAt.AddDays(-1),
            Bids = bids
                .Select((bid, index) => new Bid
                {
                    User = user(bid.BidderName),
                    Amount = bid.Amount,
                    CreatedAt = startsAt + step * (index + 1),
                })
                .ToList(),
        };
    }
}
