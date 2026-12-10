# Greitas visu API metodu patikrinimas (paleisti, kai programa veikia http://localhost:5223).
# Remiasi pradiniais (seed) duomenimis; po testu duomenys grazinami i pradine busena
# (lieka tik registracijos teste sukurtas naudotojas "testas<skaicius>").
# Naudotojai: admin / Admin123!, kiti (tomas.k, ieva.m, darius.p, ruta.s, ...) / Narys123!
# Paleidimas: powershell -ExecutionPolicy Bypass -File scripts\api-test.ps1

param([string]$Base = "http://localhost:5223")

Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$script:fail = 0
$script:n = 0
$script:token = $null

function Call($method, $path, $body = $null, $raw = $null, $contentType = "application/json") {
    $req = New-Object System.Net.Http.HttpRequestMessage ([System.Net.Http.HttpMethod]::new($method)), "$Base$path"
    if ($raw -ne $null) { $req.Content = New-Object System.Net.Http.StringContent $raw, ([Text.Encoding]::UTF8), $contentType }
    elseif ($body -ne $null) { $req.Content = New-Object System.Net.Http.StringContent (ConvertTo-Json $body -Depth 5), ([Text.Encoding]::UTF8), $contentType }
    if ($script:token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue "Bearer", $script:token }
    $res = $client.SendAsync($req).Result
    $text = $res.Content.ReadAsStringAsync().Result
    $json = $null; if ($text) { try { $json = $text | ConvertFrom-Json } catch {} }
    $type = $null; if ($res.Content.Headers.ContentType) { $type = $res.Content.Headers.ContentType.MediaType }
    [pscustomobject]@{ Code = [int]$res.StatusCode; Json = $json; Text = $text; Location = $res.Headers.Location; Type = $type }
}

function Check($name, $r, $expected, $extra = $true, [switch]$Show) {
    $script:n++
    $ok = ($r.Code -eq $expected) -and $extra
    if ($r.Code -ge 400 -and $r.Type -ne "application/problem+json") { $ok = $false }
    if (-not $ok) { $script:fail++ }
    $mark = if ($ok) { "OK  " } else { "FAIL" }
    "{0} {1,-60} -> {2} (laukta {3})" -f $mark, $name, $r.Code, $expected
    if (-not $ok -or $Show) {
        $msg = if ($r.Json.detail) { "$($r.Json.title): $($r.Json.detail)" } else { $r.Text }
        if ($r.Json.errors) { $msg += " | " + (($r.Json.errors.PSObject.Properties | ForEach-Object { "$($_.Name): $($_.Value -join '; ')" }) -join " | ") }
        "     " + $msg.Substring(0, [Math]::Min(260, $msg.Length))
    }
}

# Prisijungia ir grazina JWT zetona
function Login($user, $password) {
    $saved = $script:token; $script:token = $null
    $r = Call POST "/api/auth/login" @{ userName = $user; password = $password }
    $script:token = $saved
    if ($r.Code -ne 200) { throw "Nepavyko prisijungti kaip $user ($($r.Code))" }
    $r.Json.accessToken
}

# JWT turinys (payload) – antra zetono dalis, base64url
function JwtPayload($jwt) {
    $part = $jwt.Split(".")[1].Replace("-", "+").Replace("_", "/")
    $part += "=" * ((4 - $part.Length % 4) % 4)
    [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part)) | ConvertFrom-Json
}

# Kas siuncia uzklausas: "guest" (be zetono) arba vienas is prisijungusiu naudotoju
function As($who) {
    $script:token = if ($who -eq "guest") { $null } else { $script:tokens[$who] }
    "  -- kaip: $who"
}

$now = (Get-Date).ToUniversalTime()
$car = @{
    title = "Ford Ranger 2.0 EcoBlue Wildtrak"; description = "Pikapas su keturiu ratu pavara ir kroviniu dezes dangciu."
    make = "Ford"; model = "Ranger"; year = 2021; mileageKm = 83000; fuelType = "Diesel"; transmission = "Automatic"
    engineCapacity = 2.0; powerKw = 157; color = "Oranzine"; vin = "WF0RXXTTGRMA12345"; city = "Alytus"
    startingPrice = 26000; minIncrement = 250
    startsAt = $now.AddDays(-1).ToString("o"); endsAt = $now.AddDays(7).ToString("o")
}

"=== AUTENTIFIKACIJA (JWT) ==="
$testUser = "testas" + (Get-Random -Minimum 1000 -Maximum 99999)
$r = Call POST "/api/auth/register" @{ userName = $testUser; email = "$testUser@test.lt"; password = "Testas123" }
Check "POST   /auth/register" $r 201 ($r.Json.role -eq "Member" -and $r.Location -ne $null)
$r = Call POST "/api/auth/register" @{ userName = $testUser; email = "kitas@test.lt"; password = "Testas123" }
Check "POST   /auth/register (vardas uzimtas)" $r 409
$r = Call POST "/api/auth/register" @{ userName = "x"; email = "ne-pastas"; password = "trumpas" }
Check "POST   /auth/register (netinkami laukai)" $r 422 -Show
$r = Call POST "/api/auth/register" $null '{ "userName": ';                 Check "POST   /auth/register (sugadintas JSON)" $r 400
$r = Call POST "/api/auth/login" @{ userName = $testUser; password = "Testas123" }
Check "POST   /auth/login" $r 200 ($r.Json.accessToken -ne $null -and $r.Json.tokenType -eq "Bearer")
$payload = JwtPayload $r.Json.accessToken
Check "       zetone saugoma role (role = Member)" $r 200 ($payload.role -eq "Member" -and $payload.name -eq $testUser)
"     zetono turinys: " + ($payload | ConvertTo-Json -Compress)
$r = Call POST "/api/auth/login" @{ userName = "tomas.k"; password = "blogas" };  Check "POST   /auth/login (blogas slaptazodis)" $r 401 -Show
$r = Call POST "/api/auth/login" @{ userName = "niekas"; password = "Narys123!" }; Check "POST   /auth/login (nera naudotojo)" $r 401

$script:tokens = @{
    admin    = Login "admin" "Admin123!"
    tomas    = Login "tomas.k" "Narys123!"
    ieva     = Login "ieva.m" "Narys123!"
    darius   = Login "darius.p" "Narys123!"
    ruta     = Login "ruta.s" "Narys123!"
}
Check "       admin zetone role = Admin" ([pscustomobject]@{ Code = 200 }) 200 ((JwtPayload $script:tokens.admin).role -eq "Admin")

As guest
$r = Call GET "/api/auth/me";                          Check "GET    /auth/me be zetono" $r 401 -Show
$script:token = "blogas.zetonas.abc"
$r = Call GET "/api/auth/me";                          Check "GET    /auth/me su neteisingu zetonu" $r 401 -Show
As tomas
$r = Call GET "/api/auth/me";                          Check "GET    /auth/me" $r 200 ($r.Json.userName -eq "tomas.k" -and $r.Json.role -eq "Member")

"=== KATEGORIJOS ==="
As guest
$r = Call GET "/api/categories";                       Check "GET    /categories (sarasas)" $r 200 ($r.Json.totalCount -eq 6)
$r = Call GET "/api/categories/1";                     Check "GET    /categories/1" $r 200 ($r.Json.name -ne $null)
$r = Call GET "/api/categories/9999";                  Check "GET    /categories/9999 (nera)" $r 404
$r = Call GET "/api/categories/abc";                   Check "GET    /categories/abc (ne skaicius)" $r 404
$r = Call GET "/api/categories/99999999999";           Check "GET    /categories/99999999999 (per didelis)" $r 404
$r = Call POST "/api/categories" @{ name = "Pikapas"; description = "Automobiliai su atvira krovinine deze." }
Check "POST   /categories be zetono" $r 401
As tomas
$r = Call POST "/api/categories" @{ name = "Pikapas"; description = "Automobiliai su atvira krovinine deze." }
Check "POST   /categories kaip Member" $r 403 -Show
$r = Call DELETE "/api/categories/6";                  Check "DELETE /categories/6 kaip Member" $r 403
As admin
$r = Call POST "/api/categories" @{ name = "Pikapas"; description = "Automobiliai su atvira krovinine deze." }
Check "POST   /categories" $r 201 ($r.Location -ne $null)
$newCat = $r.Json.id
$r = Call POST "/api/categories" @{ name = "sedanas"; description = "Dublikatas su mazosiomis raidemis." }
Check "POST   /categories (dublikatas)" $r 409
$r = Call POST "/api/categories" @{ name = ""; description = "x" };  Check "POST   /categories (tusti laukai)" $r 422 -Show
$r = Call PUT "/api/categories/$newCat" @{ name = "Pikapai"; description = "Automobiliai su atvira krovinine deze ir 4x4." }
Check "PUT    /categories/$newCat" $r 200 ($r.Json.name -eq "Pikapai")
$r = Call PUT "/api/categories/9999" @{ name = "Niekas"; description = "Neegzistuojanti kategorija." }; Check "PUT    /categories/9999 (nera)" $r 404
$r = Call DELETE "/api/categories/1";                  Check "DELETE /categories/1 (turi aukcionu)" $r 409 -Show

"=== 400 / 415 / 405 / 404 ==="
As admin
$r = Call POST "/api/categories" $null '{ "name": "Blogas", ';            Check "POST   sugadintas JSON" $r 400 -Show
$r = Call POST "/api/categories" $null '';                                Check "POST   tuscias turinys" $r 400
As tomas
$r = Call POST "/api/categories/$newCat/auctions" $null '{ "year": "abc" }'; Check "POST   year = ""abc"" (netinkamas tipas)" $r 400 -Show
$r = Call POST "/api/categories/$newCat/auctions" $null '{ "fuelType": "Raketa" }'; Check "POST   fuelType = ""Raketa""" $r 400
As admin
$r = Call POST "/api/categories" $null 'name=Test' "text/plain";          Check "POST   text/plain turinys" $r 415
$r = Call PATCH "/api/categories/1" @{ name = "x" };                      Check "PATCH  /categories/1 (nepalaikomas)" $r 405
$r = Call GET "/api/automobiliai";                                        Check "GET    /api/automobiliai (nera kelio)" $r 404

"=== AUKCIONAI ==="
As guest
$r = Call GET "/api/categories/1/auctions";            Check "GET    /categories/1/auctions" $r 200 ($r.Json.totalCount -eq 2)
$r = Call GET "/api/categories/1/auctions/1";          Check "GET    /categories/1/auctions/1" $r 200 ($r.Json.fuelType -eq "Diesel" -and $r.Json.status -eq "Active")
$r = Call GET "/api/categories/2/auctions/1";          Check "GET    /categories/2/auctions/1 (ne ta kategorija)" $r 404
$r = Call GET "/api/categories/9999/auctions";         Check "GET    /categories/9999/auctions (nera kat.)" $r 404
$r = Call POST "/api/categories/$newCat/auctions" $car; Check "POST   aukcionas be zetono" $r 401
As tomas
$r = Call POST "/api/categories/$newCat/auctions" $car; Check "POST   /categories/$newCat/auctions (pardavejas tomas.k)" $r 201 ($r.Location -ne $null -and $r.Json.status -eq "Active" -and $r.Json.sellerName -eq "tomas.k")
$newAuc = $r.Json.id
$r = Call POST "/api/categories/$newCat/auctions" $car; Check "POST   (tas pats VIN)" $r 409
$r = Call POST "/api/categories/9999/auctions" $car;   Check "POST   /categories/9999/auctions (nera kat.)" $r 404
$r = Call POST "/api/categories/$newCat/auctions" @{ title = "Tik pavadinimas" }; Check "POST   (truksta lauku)" $r 422
$bad = $car.Clone(); $bad.fuelType = "Electric";       $r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (elektromobilis su variklio turiu)" $r 422 -Show
$bad = $car.Clone(); $bad.endsAt = $car.startsAt;      $r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (pabaiga = pradzia)" $r 422
$bad = $car.Clone(); $bad.startsAt = $now.AddDays(-9).ToString("o"); $bad.endsAt = $now.AddDays(-2).ToString("o")
$r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (pabaiga praeityje)" $r 422
$bad = $car.Clone(); $bad.vin = "ABC";                 $r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (neteisingas VIN)" $r 422
$bad = $car.Clone(); $bad.year = 2099;                 $r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (metai ateityje)" $r 422
$bad = $car.Clone(); $bad.startingPrice = -100;        $r = Call POST "/api/categories/$newCat/auctions" $bad; Check "POST   (neigiama kaina)" $r 422
$upd = $car.Clone(); $upd.mileageKm = 84500;           $r = Call PUT "/api/categories/$newCat/auctions/$newAuc" $upd; Check "PUT    /categories/$newCat/auctions/$newAuc" $r 200 ($r.Json.mileageKm -eq 84500)
$r = Call PUT "/api/categories/1/auctions/$newAuc" $upd; Check "PUT    (ne ta kategorija)" $r 404
As ieva
$r = Call PUT "/api/categories/$newCat/auctions/$newAuc" $upd; Check "PUT    svetimas aukcionas (ieva.m)" $r 403 -Show
$r = Call DELETE "/api/categories/$newCat/auctions/$newAuc"; Check "DELETE svetimas aukcionas (ieva.m)" $r 403
As admin
$upd2 = $car.Clone(); $upd2.vin = "WF0RXXTTGRMA99999"; $r = Call PUT "/api/categories/1/auctions/2" $upd2; Check "PUT    pasibaigusio aukciono (Corolla, admin)" $r 422 -Show
$upd2.startingPrice = 20000;                           $r = Call PUT "/api/categories/1/auctions/1" $upd2; Check "PUT    kainos keitimas, kai yra statymu (Audi, admin)" $r 422 -Show

"=== STATYMAI: SKAITYMAS ==="
$r = Call GET "/api/categories/1/auctions/1/bids";     Check "GET    /categories/1/auctions/1/bids" $r 200 ($r.Json.totalCount -eq 4 -and $r.Json.items[0].amount -eq 25500)
$r = Call GET "/api/categories/1/auctions/1/bids/1";   Check "GET    /categories/1/auctions/1/bids/1" $r 200
$r = Call GET "/api/categories/1/auctions/2/bids/1";   Check "GET    /categories/1/auctions/2/bids/1 (ne tas aukc.)" $r 404
$r = Call GET "/api/categories/2/auctions/1/bids";     Check "GET    /categories/2/auctions/1/bids (ne ta kat.)" $r 404

"=== STATYMAI: TAISYKLES IR TEISES ==="
$b = "/api/categories/$newCat/auctions/$newAuc/bids"
As guest
$r = Call POST $b @{ amount = 26000 };                 Check "POST   statymas be zetono" $r 401
As tomas
$r = Call POST $b @{ amount = 26000 };                 Check "POST   pardavejas stato savo aukcione" $r 403 -Show
As ieva
$r = Call POST $b @{ amount = 25000 };                 Check "POST   maziau nei pradine kaina (26 000)" $r 422 -Show
$r = Call POST $b @{ amount = 26000 };                 Check "POST   lygiai pradine kaina (ieva.m)" $r 201 ($r.Location -ne $null -and $r.Json.bidderName -eq "ieva.m")
$bid1 = $r.Json.id
$r = Call POST $b @{ amount = 27000 };                 Check "POST   tas pats statytojas perstato save" $r 422 -Show
As darius
$r = Call POST $b @{ amount = 26100 };                 Check "POST   maziau nei kaina + zingsnis (26 250)" $r 422 -Show
$r = Call POST $b @{ amount = 26250 };                 Check "POST   lygiai kaina + zingsnis (darius.p)" $r 201
$bid2 = $r.Json.id
$r = Call POST $b @{ amount = -5 };                    Check "POST   neigiama suma" $r 422
$r = Call PUT "$b/$bid1" @{ amount = 26500 };          Check "PUT    svetimas statymas (darius.p)" $r 403 -Show
As ieva
$r = Call PUT "$b/$bid1" @{ amount = 25900 };          Check "PUT    sumazinti statyma" $r 422 -Show
$r = Call PUT "$b/$bid1" @{ amount = 26300 };          Check "PUT    padidinti, bet < 26 250 + 250" $r 422 -Show
$r = Call PUT "$b/$bid1" @{ amount = 26500 };          Check "PUT    padidinti iki 26 500" $r 200 ($r.Json.amount -eq 26500)
$r = Call DELETE "$b/$bid2";                           Check "DELETE svetimas statymas (ieva.m)" $r 403
As admin
$r = Call DELETE "$b/$bid2";                           Check "DELETE atsaukti statyma (admin)" $r 204
As darius
$r = Call DELETE "$b/$bid2";                           Check "DELETE jau atsauktas" $r 404
As guest
$r = Call GET "/api/categories/1/auctions/2/bids";    $endedBid = $r.Json.items[0].id
As ieva
$r = Call POST "/api/categories/1/auctions/2/bids" @{ amount = 50000 }; Check "POST   i pasibaigusi aukciona" $r 422 -Show
As ruta
$r = Call PUT "/api/categories/1/auctions/2/bids/$endedBid" @{ amount = 50000 }; Check "PUT    pasibaigusio aukciono statyma (ruta.s)" $r 422
$r = Call DELETE "/api/categories/1/auctions/2/bids/$endedBid";                  Check "DELETE pasibaigusio aukciono statyma (ruta.s)" $r 422
As ieva
$r = Call POST "/api/categories/2/auctions/5/bids" @{ amount = 30000 }; Check "POST   i dar neprasidejusi aukciona (Skoda)" $r 422 -Show

"=== VALYMAS ==="
As tomas
$r = Call DELETE "/api/categories/$newCat/auctions/$newAuc"; Check "DELETE savo aukciona (su statymu, tomas.k)" $r 204
As admin
$r = Call DELETE "/api/categories/$newCat";            Check "DELETE /categories/$newCat" $r 204
$r = Call GET "/api/categories/$newCat";               Check "GET    /categories/$newCat (istrinta)" $r 404
$r = Call GET "/api/categories";                       Check "GET    /categories (vel 6)" $r 200 ($r.Json.totalCount -eq 6)
$r = Call GET "/api/categories/1/auctions/1/bids";     Check "GET    Audi statymai nepakito (4)" $r 200 ($r.Json.totalCount -eq 4)


"=== PUSLAPIAVIMAS ==="
As guest
function Rels($links) { ($links | ForEach-Object { $_.rel }) -join "," }
$r = Call GET "/api/categories?page=1&pageSize=4";     Check "GET    /categories?page=1&pageSize=4" $r 200 ($r.Json.items.Count -eq 4 -and $r.Json.totalPages -eq 2)
"     links: " + (Rels $r.Json.links)
$r = Call GET "/api/categories?page=2&pageSize=4";     Check "GET    /categories?page=2&pageSize=4" $r 200 ($r.Json.items.Count -eq 2 -and (Rels $r.Json.links) -match "previous" -and (Rels $r.Json.links) -notmatch "next")
$r = Call GET "/api/categories?page=99";               Check "GET    /categories?page=99 (tuscias puslapis)" $r 200 ($r.Json.items.Count -eq 0 -and $r.Json.totalCount -eq 6)
$r = Call GET "/api/categories?page=0";                Check "GET    ?page=0" $r 422 -Show
$r = Call GET "/api/categories?pageSize=51";           Check "GET    ?pageSize=51" $r 422
$r = Call GET "/api/categories?page=abc";              Check "GET    ?page=abc (ne skaicius)" $r 400 -Show
$r = Call GET "/api/categories/2/auctions?pageSize=1&fuelType=Diesel&page=1"
$next = ($r.Json.links | Where-Object rel -eq "next").href
Check "GET    next nuoroda islaiko filtrus" $r 200 ($next -match "fuelType=Diesel" -and $next -match "page=2")
"     next: $next"

"=== FILTRAVIMAS IR RIKIAVIMAS ==="
$r = Call GET "/api/categories?search=vis";            Check "GET    /categories?search=vis" $r 200 ($r.Json.totalCount -eq 1 -and $r.Json.items[0].name -eq "Visureigis")
$r = Call GET "/api/categories/2/auctions?status=Active";   Check "GET    universalai ?status=Active" $r 200 ($r.Json.totalCount -eq 1)
$r = Call GET "/api/categories/2/auctions?status=Upcoming"; Check "GET    universalai ?status=Upcoming" $r 200 ($r.Json.totalCount -eq 1 -and $r.Json.items[0].make -eq "Škoda")
$r = Call GET "/api/categories/2/auctions?status=Ended";    Check "GET    universalai ?status=Ended" $r 200 ($r.Json.totalCount -eq 1)
$r = Call GET "/api/categories/2/auctions?fuelType=Diesel"; Check "GET    universalai ?fuelType=Diesel" $r 200 ($r.Json.totalCount -eq 2)
$r = Call GET "/api/categories/1/auctions?minPrice=20000";  Check "GET    sedanai ?minPrice=20000 (dabartine kaina)" $r 200 ($r.Json.totalCount -eq 1 -and $r.Json.items[0].make -eq "Audi")
$r = Call GET "/api/categories/2/auctions?make=bmw";        Check "GET    universalai ?make=bmw" $r 200 ($r.Json.totalCount -eq 1)
$r = Call GET "/api/categories/2/auctions?sort=-price";     Check "GET    universalai ?sort=-price" $r 200 ($r.Json.items[0].make -eq "Škoda")
$r = Call GET "/api/categories/2/auctions?sort=year";       Check "GET    universalai ?sort=year" $r 200 ($r.Json.items[0].year -eq 2018)
$r = Call GET "/api/categories/2/auctions?minYear=2019&maxMileage=150000"; Check "GET    ?minYear=2019&maxMileage=150000" $r 200 ($r.Json.totalCount -eq 2)
$r = Call GET "/api/categories/1/auctions/1/bids?minAmount=25000";  Check "GET    Audi statymai ?minAmount=25000" $r 200 ($r.Json.totalCount -eq 2)
$r = Call GET "/api/categories/1/auctions/1/bids?bidderName=tomas"; Check "GET    Audi statymai ?bidderName=tomas" $r 200 ($r.Json.totalCount -eq 2)
$r = Call GET "/api/categories/1/auctions?minPrice=5000&maxPrice=1000"; Check "GET    minPrice > maxPrice" $r 422 -Show
$r = Call GET "/api/categories/1/auctions?sort=color";      Check "GET    ?sort=color (nepalaikomas)" $r 422
$r = Call GET "/api/categories/1/auctions?status=Parduota"; Check "GET    ?status=Parduota (nera tokios)" $r 400

"=== HYPERMEDIA ==="
$r = Call GET "/api/categories/1/auctions/1";          Check "GET    aktyvus aukcionas turi place-bid" $r 200 ((Rels $r.Json.links) -match "place-bid" -and (Rels $r.Json.links) -match "update")
"     links: " + (Rels $r.Json.links)
$r = Call GET "/api/categories/1/auctions/2";          Check "GET    pasibaiges: be place-bid ir update" $r 200 ((Rels $r.Json.links) -notmatch "place-bid" -and (Rels $r.Json.links) -notmatch "update")
"     links: " + (Rels $r.Json.links)
$r = Call GET "/api/categories/1";                     Check "GET    kategorija su aukcionais: be delete" $r 200 ((Rels $r.Json.links) -notmatch "delete" -and $r.Json.auctionCount -eq 2)
$r = Call GET "/api/categories/1/auctions/1/bids/1";   Check "GET    aktyvaus aukciono statymas: update, delete" $r 200 ((Rels $r.Json.links) -match "update")

"=== SUVESTINE ==="
$r = Call GET "/api/categories/1/auctions/1/summary";  Check "GET    Audi suvestine" $r 200 ($r.Json.category.name -eq "Sedanas" -and $r.Json.bidCount -eq 4 -and $r.Json.uniqueBidders -eq 3 -and $r.Json.nextMinimumBid -eq 25750 -and $r.Json.leadingBid.bidderName -eq "darius.p" -and $r.Json.winner -eq $null -and $r.Json.recentBids.Count -eq 4)
"     " + ($r.Json | Select-Object currentPrice, nextMinimumBid, bidCount, uniqueBidders, timeRemaining | ConvertTo-Json -Compress)
$r = Call GET "/api/categories/1/auctions/2/summary";  Check "GET    Corolla (pasibaiges) suvestine" $r 200 ($r.Json.winner.bidderName -eq "ruta.s" -and $r.Json.leadingBid -eq $null -and $r.Json.nextMinimumBid -eq $null)
"     winner: $($r.Json.winner.bidderName) $($r.Json.winner.amount) | $($r.Json.timeRemaining)"
$r = Call GET "/api/categories/2/auctions/5/summary";  Check "GET    Skoda (neprasidejes) suvestine" $r 200 ($r.Json.bidCount -eq 0 -and $r.Json.timeRemaining -match "Prasid")
$r = Call GET "/api/categories/2/auctions/1/summary";  Check "GET    suvestine ne toje kategorijoje" $r 404

""
"Is viso: $script:n, nepavyko: $script:fail"
