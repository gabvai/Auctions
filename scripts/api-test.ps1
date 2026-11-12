# Greitas visu API metodu patikrinimas (paleisti, kai programa veikia http://localhost:5223).
# Remiasi pradiniais (seed) duomenimis; po testu duomenys grazinami i pradine busena.
# Paleidimas: powershell -ExecutionPolicy Bypass -File scripts\api-test.ps1

param([string]$Base = "http://localhost:5223")

Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$script:fail = 0
$script:n = 0

function Call($method, $path, $body = $null, $raw = $null, $contentType = "application/json") {
    $req = New-Object System.Net.Http.HttpRequestMessage ([System.Net.Http.HttpMethod]::new($method)), "$Base$path"
    if ($raw -ne $null) { $req.Content = New-Object System.Net.Http.StringContent $raw, ([Text.Encoding]::UTF8), $contentType }
    elseif ($body -ne $null) { $req.Content = New-Object System.Net.Http.StringContent (ConvertTo-Json $body -Depth 5), ([Text.Encoding]::UTF8), $contentType }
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

$now = (Get-Date).ToUniversalTime()
$car = @{
    title = "Ford Ranger 2.0 EcoBlue Wildtrak"; description = "Pikapas su keturiu ratu pavara ir kroviniu dezes dangciu."
    make = "Ford"; model = "Ranger"; year = 2021; mileageKm = 83000; fuelType = "Diesel"; transmission = "Automatic"
    engineCapacity = 2.0; powerKw = 157; color = "Oranzine"; vin = "WF0RXXTTGRMA12345"; city = "Alytus"
    startingPrice = 26000; minIncrement = 250
    startsAt = $now.AddDays(-1).ToString("o"); endsAt = $now.AddDays(7).ToString("o")
}

"=== KATEGORIJOS ==="
$r = Call GET "/api/categories";                       Check "GET    /categories (sarasas)" $r 200 ($r.Json.Count -eq 6)
$r = Call GET "/api/categories/1";                     Check "GET    /categories/1" $r 200 ($r.Json.name -ne $null)
$r = Call GET "/api/categories/9999";                  Check "GET    /categories/9999 (nera)" $r 404
$r = Call GET "/api/categories/abc";                   Check "GET    /categories/abc (ne skaicius)" $r 404
$r = Call GET "/api/categories/99999999999";           Check "GET    /categories/99999999999 (per didelis)" $r 404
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
$r = Call POST "/api/categories" $null '{ "name": "Blogas", ';            Check "POST   sugadintas JSON" $r 400 -Show
$r = Call POST "/api/categories" $null '';                                Check "POST   tuscias turinys" $r 400
$r = Call POST "/api/categories/$newCat/auctions" $null '{ "year": "abc" }'; Check "POST   year = ""abc"" (netinkamas tipas)" $r 400 -Show
$r = Call POST "/api/categories/$newCat/auctions" $null '{ "fuelType": "Raketa" }'; Check "POST   fuelType = ""Raketa""" $r 400
$r = Call POST "/api/categories" $null 'name=Test' "text/plain";          Check "POST   text/plain turinys" $r 415
$r = Call PATCH "/api/categories/1" @{ name = "x" };                      Check "PATCH  /categories/1 (nepalaikomas)" $r 405
$r = Call GET "/api/automobiliai";                                        Check "GET    /api/automobiliai (nera kelio)" $r 404

"=== AUKCIONAI ==="
$r = Call GET "/api/categories/1/auctions";            Check "GET    /categories/1/auctions" $r 200 ($r.Json.Count -eq 2)
$r = Call GET "/api/categories/1/auctions/1";          Check "GET    /categories/1/auctions/1" $r 200 ($r.Json.fuelType -eq "Diesel" -and $r.Json.status -eq "Active")
$r = Call GET "/api/categories/2/auctions/1";          Check "GET    /categories/2/auctions/1 (ne ta kategorija)" $r 404
$r = Call GET "/api/categories/9999/auctions";         Check "GET    /categories/9999/auctions (nera kat.)" $r 404
$r = Call POST "/api/categories/$newCat/auctions" $car; Check "POST   /categories/$newCat/auctions" $r 201 ($r.Location -ne $null -and $r.Json.status -eq "Active")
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
$upd2 = $car.Clone(); $upd2.vin = "WF0RXXTTGRMA99999"; $r = Call PUT "/api/categories/1/auctions/2" $upd2; Check "PUT    pasibaigusio aukciono (Corolla)" $r 422 -Show
$upd2.startingPrice = 20000;                           $r = Call PUT "/api/categories/1/auctions/1" $upd2; Check "PUT    kainos keitimas, kai yra statymu (Audi)" $r 422 -Show

"=== STATYMAI: SKAITYMAS ==="
$r = Call GET "/api/categories/1/auctions/1/bids";     Check "GET    /categories/1/auctions/1/bids" $r 200 ($r.Json.Count -eq 4 -and $r.Json[0].amount -eq 25500)
$r = Call GET "/api/categories/1/auctions/1/bids/1";   Check "GET    /categories/1/auctions/1/bids/1" $r 200
$r = Call GET "/api/categories/1/auctions/2/bids/1";   Check "GET    /categories/1/auctions/2/bids/1 (ne tas aukc.)" $r 404
$r = Call GET "/api/categories/2/auctions/1/bids";     Check "GET    /categories/2/auctions/1/bids (ne ta kat.)" $r 404

"=== STATYMAI: TAISYKLES ==="
$b = "/api/categories/$newCat/auctions/$newAuc/bids"
$r = Call POST $b @{ amount = 25000; bidderName = "Testas T." };  Check "POST   maziau nei pradine kaina (26 000)" $r 422 -Show
$r = Call POST $b @{ amount = 26000; bidderName = "Testas T." };  Check "POST   lygiai pradine kaina" $r 201 ($r.Location -ne $null)
$bid1 = $r.Json.id
$r = Call POST $b @{ amount = 27000; bidderName = "testas t." };  Check "POST   tas pats statytojas perstato save" $r 422 -Show
$r = Call POST $b @{ amount = 26100; bidderName = "Antras A." };  Check "POST   maziau nei kaina + zingsnis (26 250)" $r 422 -Show
$r = Call POST $b @{ amount = 26250; bidderName = "Antras A." };  Check "POST   lygiai kaina + zingsnis" $r 201
$bid2 = $r.Json.id
$r = Call POST $b @{ amount = -5; bidderName = "" };              Check "POST   neigiama suma, tuscias vardas" $r 422
$r = Call PUT "$b/$bid1" @{ amount = 25900 };                     Check "PUT    sumazinti statyma" $r 422 -Show
$r = Call PUT "$b/$bid1" @{ amount = 26300 };                     Check "PUT    padidinti, bet < 26 250 + 250" $r 422 -Show
$r = Call PUT "$b/$bid1" @{ amount = 26500 };                     Check "PUT    padidinti iki 26 500" $r 200 ($r.Json.amount -eq 26500)
$r = Call DELETE "$b/$bid2";                                      Check "DELETE atsaukti statyma" $r 204
$r = Call DELETE "$b/$bid2";                                      Check "DELETE jau atsauktas" $r 404
$r = Call GET "/api/categories/1/auctions/2/bids";    $endedBid = $r.Json[0].id
$r = Call POST "/api/categories/1/auctions/2/bids" @{ amount = 50000; bidderName = "Velyvas V." }; Check "POST   i pasibaigusi aukciona" $r 422 -Show
$r = Call PUT "/api/categories/1/auctions/2/bids/$endedBid" @{ amount = 50000 }; Check "PUT    pasibaigusio aukciono statyma" $r 422
$r = Call DELETE "/api/categories/1/auctions/2/bids/$endedBid";                  Check "DELETE pasibaigusio aukciono statyma" $r 422
$r = Call POST "/api/categories/2/auctions/5/bids" @{ amount = 30000; bidderName = "Skubus S." }; Check "POST   i dar neprasidejusi aukciona (Skoda)" $r 422 -Show

"=== VALYMAS ==="
$r = Call DELETE "/api/categories/$newCat/auctions/$newAuc"; Check "DELETE aukciona (su statymu)" $r 204
$r = Call DELETE "/api/categories/$newCat";            Check "DELETE /categories/$newCat" $r 204
$r = Call GET "/api/categories/$newCat";               Check "GET    /categories/$newCat (istrinta)" $r 404
$r = Call GET "/api/categories";                       Check "GET    /categories (vel 6)" $r 200 ($r.Json.Count -eq 6)
$r = Call GET "/api/categories/1/auctions/1/bids";     Check "GET    Audi statymai nepakito (4)" $r 200 ($r.Json.Count -eq 4)

""
"Is viso: $script:n, nepavyko: $script:fail"
