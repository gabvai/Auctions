namespace AuctionApi.Dtos;

/// <summary>
/// Hypermedia nuoroda (HATEOAS): ką klientas gali daryti toliau su šiuo resursu.
/// </summary>
/// <param name="Rel">Nuorodos paskirtis, pvz., "self", "update", "bids", "next".</param>
/// <param name="Href">Resurso adresas.</param>
/// <param name="Method">HTTP metodas, kurį reikia naudoti.</param>
public record LinkDto(string Rel, string Href, string Method);

/// <summary>Vienas sąrašo puslapis su informacija apie visus puslapius ir navigacijos nuorodomis.</summary>
public record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyList<LinkDto> Links);
