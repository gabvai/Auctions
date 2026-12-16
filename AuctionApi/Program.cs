using System.Text.Json.Serialization;
using AuctionApi.Auth;
using AuctionApi.Data;
using AuctionApi.Infrastructure;
using AuctionApi.Infrastructure.OpenApi;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Paslaugų registracija (Dependency Injection konteineris)
// Enum reikšmės JSON'e rašomos tekstu ("Diesel"), o ne skaičiumi (1)
// Validacijos klaidose laukai vadinami taip pat kaip JSON'e ("engineCapacity", ne "EngineCapacity")
builder.Services.AddControllers(options =>
    {
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        ValidationResponses.ConfigureMessages(options.ModelBindingMessageProvider);
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Skaičiai turi būti skaičiai: "year": "2020" (tekstas) laikomas klaida (400)
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

// Validacijos klaidos: 400 – sugadinta užklausa, 422 – netinkamos reikšmės
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = ValidationResponses.Create);

// Visos klaidos grąžinamos vienodu ProblemDetails (application/problem+json) formatu
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ---------- Autentifikacija ir autorizacija (JWT) ----------

// JWT nustatymai tikrinami paleidžiant programą – be rakto programa nepasileis
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.Section))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Nerasta 'Jwt' skiltis nustatymuose.");

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Teiginių pavadinimai paliekami tokie, kokie yra žetone ("sub", "name", "role")
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TokenService.SigningKey(jwt.Key),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            // [Authorize(Roles = "Admin")] tikrina "role" teiginį žetone
            NameClaimType = AuthClaims.UserName,
            RoleClaimType = AuthClaims.Role,
        };

        // 401 / 403 atsakymai – tokiu pačiu ProblemDetails formatu kaip ir kitos klaidos
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var detail = context.AuthenticateFailure switch
                {
                    SecurityTokenExpiredException => "Žetono galiojimas baigėsi. Prisijunkite iš naujo.",
                    not null => "Žetonas neteisingas.",
                    _ => "Šiam veiksmui reikia prisijungti. Siųskite antraštę Authorization: Bearer <žetonas>.",
                };
                await WriteProblem(context.HttpContext, StatusCodes.Status401Unauthorized, "Neautentifikuota", detail);
            },
            OnForbidden = context => WriteProblem(
                context.HttpContext,
                StatusCodes.Status403Forbidden,
                "Prieiga draudžiama",
                "Jūsų rolė neturi teisės atlikti šio veiksmo."),
        };
    });

builder.Services.AddAuthorization();

// OpenAPI specifikacijos generavimas (pasiekiama adresu /openapi/v1.json)
builder.Services.AddOpenApi(options => OpenApiSetup.Configure(options));

// Duomenų bazė: PostgreSQL per EF Core.
// Prisijungimo eilutė imama iš appsettings.json, o slaptažodis – iš user-secrets.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Nerasta prisijungimo eilutė 'DefaultConnection'.");

builder.Services.AddDbContext<AuctionDbContext>(options => options
    .UseNpgsql(connectionString)
    // Pradiniai duomenys įrašomi automatiškai po migracijų, jei DB tuščia
    .UseSeeding((context, _) => SeedData.Seed((AuctionDbContext)context))
    .UseAsyncSeeding((context, _, cancellationToken) =>
        SeedData.SeedAsync((AuctionDbContext)context, cancellationToken)));

// Pradinių naudotojų slaptažodžiai: kūrimo aplinkoje – numatytieji, produkcijoje – tik iš aplinkos kintamųjų
SeedData.ConfigurePasswords(builder.Configuration, builder.Environment);

var app = builder.Build();

// Paleidžiant programą automatiškai sukuriama / atnaujinama DB ir įrašomi pradiniai duomenys
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();
    db.Database.Migrate();

    app.Logger.LogInformation(
        "Duomenų bazė paruošta: {Categories} kategorijų, {Auctions} aukcionų, {Bids} statymų.",
        db.Categories.Count(), db.Auctions.Count(), db.Bids.Count());
}

// HTTP užklausų apdorojimo grandinė (middleware pipeline)

// Neapdorotos išimtys → GlobalExceptionHandler
app.UseExceptionHandler();

// Tušti klaidų atsakymai (pvz., 404 neegzistuojančiam keliui, 405 netinkamam metodui) → ProblemDetails
app.UseStatusCodePages();

// OpenAPI ir Swagger UI – ir viešoje sistemoje, nes į juos veda svetainės nuoroda „API dokumentacija“
app.MapOpenApi();

// Swagger UI – naršyklėje matomi ir išbandomi visi API metodai (adresu /swagger)
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Aukcionų sistemos API v1");
    options.EnablePersistAuthorization();   // įvestas žetonas išlieka perkrovus puslapį
});

app.UseHttpsRedirection();

// React svetainės failai (Docker atvaizde jie nukopijuojami į wwwroot); "/" → index.html
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();   // perskaito JWT žetoną ir nustato naudotoją (User)
app.UseAuthorization();    // patikrina [Authorize] taisykles

app.MapControllers();

// React Router maršrutai (pvz., /aukcionai/1/2) – visiems adresams, kurie nėra API ir ne failai, grąžinamas index.html
app.MapFallbackToFile("{*path:nonfile:regex(^(?!api/|api$|openapi/|swagger).*$)}", "index.html");

app.Run();

static async Task WriteProblem(HttpContext httpContext, int statusCode, string title, string detail)
{
    httpContext.Response.StatusCode = statusCode;
    var problems = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
    await problems.WriteAsync(new ProblemDetailsContext
    {
        HttpContext = httpContext,
        ProblemDetails = { Status = statusCode, Title = title, Detail = detail },
    });
}
