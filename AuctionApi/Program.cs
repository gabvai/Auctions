var builder = WebApplication.CreateBuilder(args);

// Paslaugų registracija (Dependency Injection konteineris)
builder.Services.AddControllers();

// OpenAPI specifikacijos generavimas (pasiekiama adresu /openapi/v1.json)
builder.Services.AddOpenApi();

var app = builder.Build();

// HTTP užklausų apdorojimo grandinė (middleware pipeline)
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
