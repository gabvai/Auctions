# Automobilių aukcionų sistema – REST API

KTU laboratoriniai darbai: **1 lab'as** – REST API, **2 lab'as** – autentifikacija ir autorizacija su JWT.

Hierarchija: **Kategorija** (kėbulo tipas) → **Aukcionas** (automobilis) → **Statymas**.

## Technologijos

- .NET 10, ASP.NET Core Web API
- PostgreSQL + Entity Framework Core (migracijos, pradiniai duomenys)
- JWT (`Microsoft.AspNetCore.Authentication.JwtBearer`), slaptažodžiai saugomi maišos pavidalu (PBKDF2, `PasswordHasher`)
- OpenAPI 3.1 specifikacija + Swagger UI

## Paleidimas

1. Įjungti PostgreSQL (`localhost:5432`, naudotojas `postgres`).
2. Vieną kartą išsaugoti DB slaptažodį (jis laikomas tik šiame kompiuteryje, user-secrets):
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts\set-db-password.ps1
   ```
3. Paleisti programą:
   ```powershell
   cd AuctionApi
   dotnet run
   ```
   Paleidžiant automatiškai sukuriama / atnaujinama DB `aukcionai` ir įrašomi pradiniai duomenys.
4. Atidaryti Swagger UI: <http://localhost:5223/swagger>

## Testai (demonstracijai)

Kai programa veikia:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\api-test.ps1
```

Skriptas per kelias sekundes patikrina ~110 atvejų: visus metodus, 400 / 401 / 403 / 404 / 409 / 415 / 422,
201 sukūrus ir 204 ištrynus. Po testų duomenys grąžinami į pradinę būseną.

## Autentifikacija ir autorizacija (2 lab'as)

1. Prisijungti: `POST /api/auth/login` → atsakyme `accessToken`.
2. Kitose užklausose siųsti antraštę `Authorization: Bearer <accessToken>`.
   Swagger UI: mygtukas **Authorize** → įklijuoti žetoną.

Žetonas pasirašomas HMAC-SHA256 ir galioja 60 min. **Rolė saugoma žetono viduje** (`role` teiginys):

```json
{ "sub": "3", "name": "ieva.m", "role": "Member", "iss": "AuctionApi", "aud": "AuctionApiClients", "exp": 1796942692 }
```

Serveris rolę ima iš žetono (`[Authorize(Roles = "Admin")]`), DB kiekvienai užklausai neskaito.

### Rolės

| Veiksmas | Svečias (be žetono) | Member | Admin |
|---|:-:|:-:|:-:|
| Skaityti (visi GET) | ✅ | ✅ | ✅ |
| Registruotis, prisijungti | ✅ | ✅ | ✅ |
| Kategorijos: kurti / keisti / trinti | ❌ 401 | ❌ 403 | ✅ |
| Aukcionas: kurti (tampa pardavėju) | ❌ 401 | ✅ | ✅ |
| Aukcionas: keisti / trinti | ❌ 401 | tik **savo** | ✅ bet kurį |
| Statymas: statyti | ❌ 401 | ✅, bet ne savo aukcione (403) | ✅ |
| Statymas: padidinti (PUT) | ❌ 401 | tik **savo** | tik **savo** |
| Statymas: atšaukti (DELETE) | ❌ 401 | tik **savo** | ✅ bet kurį |

- **401 Unauthorized** – nėra žetono, jis neteisingas arba pasibaigęs (taip pat – blogi prisijungimo duomenys).
- **403 Forbidden** – žetonas geras, bet rolė neturi teisės arba resursas priklauso kitam naudotojui.
- Registruojantis visada suteikiama rolė `Member` – administratoriumi užsiregistruoti negalima.

### Pradiniai naudotojai

| Naudotojas | Slaptažodis | Rolė | Pastaba |
|---|---|---|---|
| `admin` | `Admin123!` | Admin | |
| `greta.p`, `vytautas.a` | `Narys123!` | Member | pradinių aukcionų pardavėjai |
| `tomas.k`, `ieva.m`, `darius.p`, `ruta.s`, … | `Narys123!` | Member | pradinių statymų autoriai |

## API metodai

| Metodas | Kelias | Teisės | Sėkmės kodas |
|---|---|---|---|
| POST | `/api/auth/register` | visi | 201 |
| POST | `/api/auth/login` | visi | 200 |
| GET | `/api/auth/me` | prisijungęs | 200 |
| GET | `/api/categories` | visi | 200 |
| GET | `/api/categories/{categoryId}` | visi | 200 |
| POST | `/api/categories` | Admin | 201 |
| PUT | `/api/categories/{categoryId}` | Admin | 200 |
| DELETE | `/api/categories/{categoryId}` | Admin | 204 |
| GET | `/api/categories/{categoryId}/auctions` | visi | 200 |
| GET | `/api/categories/{categoryId}/auctions/{auctionId}` | visi | 200 |
| GET | `/api/categories/{categoryId}/auctions/{auctionId}/summary` | visi | 200 |
| POST | `/api/categories/{categoryId}/auctions` | prisijungęs | 201 |
| PUT | `/api/categories/{categoryId}/auctions/{auctionId}` | pardavėjas / Admin | 200 |
| DELETE | `/api/categories/{categoryId}/auctions/{auctionId}` | pardavėjas / Admin | 204 |
| GET | `/api/categories/{categoryId}/auctions/{auctionId}/bids` | visi | 200 |
| GET | `/api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}` | visi | 200 |
| POST | `/api/categories/{categoryId}/auctions/{auctionId}/bids` | prisijungęs (ne pardavėjas) | 201 |
| PUT | `/api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}` | statymo autorius | 200 |
| DELETE | `/api/categories/{categoryId}/auctions/{auctionId}/bids/{bidId}` | autorius / Admin | 204 |

Visos klaidos grąžinamos `application/problem+json` formatu (RFC 9457):
400 – sugadinta užklausa, 401 – neprisijungta, 403 – neleidžiama, 404 – nerasta,
409 – konfliktas (dublikatas), 422 – netinkami duomenys arba pažeista verslo taisyklė.

Pilna specifikacija: [`docs/openapi.json`](docs/openapi.json) (veikiant programai – `/openapi/v1.json`).

## Projekto struktūra

```
AuctionApi/
  Auth/            JWT nustatymai ir žetonų kūrimas
  Controllers/     Auth, Categories, Auctions, Bids
  Data/            DbContext ir pradiniai duomenys
  Dtos/            API užklausų / atsakymų objektai
  Infrastructure/  klaidų apdorojimas, hypermedia nuorodos, OpenAPI
  Migrations/      EF Core migracijos
  Models/          DB esybės: User, Category, Auction, Bid
docs/openapi.json  OpenAPI specifikacija
scripts/           testų ir DB slaptažodžio skriptai
```

> Pastaba: JWT raktas (`Jwt:Key`) laikomas `appsettings.Development.json` – tik kūrimo aplinkai.
> Tikroje aplinkoje jis turėtų būti nustatomas per aplinkos kintamąjį arba user-secrets.
