using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AuctionApi.Infrastructure;

/// <summary>
/// Paskutinė apsaugos linija: bet kokia neapdorota išimtis paverčiama tvarkingu
/// ProblemDetails atsakymu, o žinomos situacijos – teisingu kodu vietoje 500.
/// </summary>
public class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            // Užklausos nepavyko perskaityti (pvz., per didelis turinys, nutrūkęs ryšys)
            BadHttpRequestException badRequest =>
                (badRequest.StatusCode, "Neteisinga užklausa", "Užklausos nepavyko apdoroti."),

            // Du lygiagretūs veiksmai bandė įrašyti tą patį unikalų įrašą (pvz., tą patį VIN)
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "Konfliktas", "Toks įrašas jau egzistuoja."),

            // Įrašas susijęs su kitais duomenimis (pvz., bandoma ištrinti kategoriją su aukcionais)
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
                (StatusCodes.Status409Conflict, "Konfliktas", "Įrašas susijęs su kitais duomenimis."),

            // Klientas nutraukė užklausą
            OperationCanceledException =>
                (StatusCodes.Status400BadRequest, "Užklausa nutraukta", "Užklausa buvo nutraukta."),

            _ => (StatusCodes.Status500InternalServerError, "Serverio klaida", "Įvyko netikėta klaida."),
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Neapdorota klaida apdorojant {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("Išimtis paversta {StatusCode} atsakymu: {Message}", statusCode, exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
            },
        });
    }
}
