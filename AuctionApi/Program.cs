using System.Text.Json.Serialization;
using AuctionApi.Data;
using AuctionApi.Infrastructure;
using AuctionApi.Infrastructure.OpenApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;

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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI – naršyklėje matomi ir išbandomi visi API metodai (adresu /swagger)
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Aukcionų sistemos API v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
