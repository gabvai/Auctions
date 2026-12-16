# Automobilių aukcionų sistema – REST API

KTU laboratoriniai darbai: **1 lab'as** – REST API, **2 lab'as** – autentifikacija ir autorizacija su JWT,
**3 lab'as** – naudotojo sąsaja (šiuo metu – sąsajos projektas, wireframe'ai).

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

### Naudotojo sąsaja (AuctionUi)

Reikia [Node.js](https://nodejs.org) 20.19+ arba 22.12+. API turi veikti (žr. 3 žingsnį).

```powershell
cd AuctionUi
npm install      # tik pirmą kartą
npm run dev
```

Atidaryti <http://localhost:5173>. Užklausos į `/api` per Vite proxy persiunčiamos į API (`localhost:5223`), todėl CORS nereikia.

## Talpinimas debesyje (Render)

Svetainė ir API talpinami kaip vienas Docker konteineris ([`Dockerfile`](Dockerfile)): sukompiliuota React svetainė
patiekiama iš .NET serverio `wwwroot`, todėl CORS nereikia. Paleidžiant automatiškai pritaikomos DB migracijos ir,
jei DB tuščia, įrašomi pradiniai duomenys.

Aplinkos kintamieji (reikšmės į Git nekeliamos):

| Kintamasis | Paskirtis |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL prisijungimas: `Host=…;Port=5432;Database=…;Username=…;Password=…` |
| `Jwt__Key` | JWT parašo raktas, bent 32 simboliai |
| `Seed__AdminPassword` | Pradinio administratoriaus `admin` slaptažodis |
| `Seed__MemberPassword` | Pradinių narių slaptažodis |

Produkcijoje programa nepasileidžia be JWT rakto ir be saugių pradinių slaptažodžių – žemiau nurodyti demonstraciniai
slaptažodžiai (`Admin123!`, `Narys123!`) galioja tik vietinėje kūrimo aplinkoje.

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

## Naudotojo sąsajos projektas (3 lab'as)

Wireframe'ai nupiešti Excalidraw stiliumi. `.excalidraw` failus galima atidaryti ir redaguoti
<https://excalidraw.com> (meniu → *Open*); šalia – PNG kopijos. Visi failai: [`docs/wireframes/`](docs/wireframes/).

| Langas | Paskirtis | API | Desktop | Mobile |
|---|---|---|---|---|
| 01 Aukcionų sąrašas | Kategorijos pasirinkimas, filtrai, rikiavimas, aukcionų kortelės, puslapiavimas; mobile – hamburger meniu | `GET /api/categories`, `GET .../auctions` | [PNG](docs/wireframes/01-aukcionu-sarasas-desktop.png) | [PNG](docs/wireframes/01-aukcionu-sarasas-mobile.png) |
| 02 Aukciono detalės | Automobilio duomenys, dabartinė kaina, statymo forma, statymų sąrašas, savininko veiksmai | `GET .../summary`, `.../bids` | [PNG](docs/wireframes/02-aukciono-detales-desktop.png) | [PNG](docs/wireframes/02-aukciono-detales-mobile.png) |
| 03 Prisijungimas ir registracija | Prisijungimas (JWT) ir naujo nario registracija | `POST /api/auth/login`, `/register` | [PNG](docs/wireframes/03-prisijungimas-registracija-desktop.png) | [PNG](docs/wireframes/03-prisijungimas-registracija-mobile.png) |
| 04 Aukciono forma | Ta pati forma kūrimui ir redagavimui | `POST`, `PUT .../auctions` | [PNG](docs/wireframes/04-aukciono-forma-desktop.png) | [PNG](docs/wireframes/04-aukciono-forma-mobile.png) |
| 05 Statymo patvirtinimas | Modalinis langas prieš pateikiant statymą | `POST .../bids` | [PNG](docs/wireframes/05-statymo-modalas-desktop.png) | [PNG](docs/wireframes/05-statymo-modalas-mobile.png) |
| 06 Kategorijų valdymas | Administratoriaus kategorijų sąrašas, paieška, kūrimas, redagavimas, trynimas | `/api/categories` | [PNG](docs/wireframes/06-kategoriju-valdymas-desktop.png) | [PNG](docs/wireframes/06-kategoriju-valdymas-mobile.png) |

Maketuose punktyrine etikete pažymėta, kuriai rolei (Svečias, Prisijungęs, Admin) ar savininkui elementas matomas.
API neturi automobilio nuotraukos lauko, todėl nuotraukos vietoje bus rodoma statinė iliustracija.

### Naudotojo sąsajos funkcijos

| Langas | Ką gali naudotojas | Kas mato |
|---|---|---|
| Aukcionų sąrašas | Pasirinkti kategoriją, filtruoti (paieška, markė, kuras, pavarų dėžė, būsena, kaina, metai, rida), rikiuoti, vartyti puslapius | Visi |
| Aukciono detalės | Matyti automobilio duomenis, dabartinę kainą, likusį laiką, laimėtoją ir statymų sąrašą | Visi |
| Statymas | Pateikti statymą per patvirtinimo langą; savo statymą padidinti ar atšaukti, kol aukcionas vyksta | Prisijungęs, ne pardavėjas |
| Aukciono forma | Sukurti aukcioną; redaguoti, kol aukcionas nepasibaigęs | Prisijungęs; redaguoti – pardavėjas / Admin |
| Aukciono trynimas | Ištrinti aukcioną | Pardavėjas / Admin |
| Kategorijų valdymas | Ieškoti, kurti, redaguoti, trinti (tuščias) kategorijas | Admin |
| Prisijungimas / registracija | Prisijungti, užsiregistruoti (gaunama rolė „Narys“); prisijungęs – atsijungti | Svečias |

API klaidos (400, 401, 403, 404, 409, 422) rodomos naudotojui suprantamai, validacijos klaidos – prie atitinkamų laukų.
Sąsajoje naudojami transitions (mygtukai, nuorodos, kortelės) ir animacijos (meniu, modalinis langas); jie išjungiami,
jei naudotojo sistemoje pasirinkta mažinti judesį. Modalinį langą ir mobilų meniu galima uždaryti klavišu `Esc`.

### Spalvų paletė

| Paskirtis | Spalva |
|---|---|
| Kortelės | `#FFFFFF` (balta) |
| Puslapio fonas | `#F3F4F6` (šviesiai pilka) |
| Meniu ir tekstas | `#27272A` (tamsiai pilka) |
| Mygtukai ir akcentai | `#B91C1C` (raudona) |

Kontrastas (WCAG AA ≥ 4,5:1): tekstas `#27272A` ant `#F3F4F6` – 13,5:1; baltas tekstas ant `#B91C1C` – 6,5:1.

### Šriftas

[Poppins](https://fonts.google.com/specimen/Poppins) (Google Fonts) – vienas šriftas visai svetainei, palaiko lietuviškas raides.

### Responsive išdėstymas

Vienas breakpoint'as – **768 px**:

- **≥ 768 px (desktop):** horizontalus meniu header'yje, filtrų skydelis kairėje, aukcionų kortelės tinklelyje po 3, formos – 2 stulpeliais.
- **< 768 px (mobile):** hamburger meniu, viskas viename stulpelyje, filtrai išskleidžiami mygtuku „Filtrai“.
- Paveikslėliai mažėja kartu su konteineriu (`max-width: 100%`).

## Projekto struktūra

```
AuctionUi/         naudotojo sąsaja (React + Vite)
  src/api/         API klientas (JWT antraštė, klaidų apdorojimas)
  src/auth/        prisijungimas, rolės, apsaugoti maršrutai
  src/components/  bendras maketas: Header, Content, Footer
  src/pages/       langai pagal wireframe'us
AuctionApi/
  Auth/            JWT nustatymai ir žetonų kūrimas
  Controllers/     Auth, Categories, Auctions, Bids
  Data/            DbContext ir pradiniai duomenys
  Dtos/            API užklausų / atsakymų objektai
  Infrastructure/  klaidų apdorojimas, hypermedia nuorodos, OpenAPI
  Migrations/      EF Core migracijos
  Models/          DB esybės: User, Category, Auction, Bid
docs/openapi.json  OpenAPI specifikacija
docs/wireframes/   naudotojo sąsajos maketai (.excalidraw + .png)
scripts/           testų ir DB slaptažodžio skriptai
```

> Pastaba: JWT raktas (`Jwt:Key`) laikomas `appsettings.Development.json` – tik kūrimo aplinkai.
> Tikroje aplinkoje jis turėtų būti nustatomas per aplinkos kintamąjį arba user-secrets.
