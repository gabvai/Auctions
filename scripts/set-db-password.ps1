# Išsaugo PostgreSQL prisijungimo eilutę su slaptažodžiu į .NET user-secrets.
# Slaptažodis laikomas tik šiame kompiuteryje (%APPDATA%\Microsoft\UserSecrets) ir nepatenka į Git.

$project = Join-Path $PSScriptRoot "..\AuctionApi\AuctionApi.csproj"

$secure = Read-Host "Iveskite PostgreSQL (postgres) slaptazodi" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

$connection = "Host=localhost;Port=5432;Database=aukcionai;Username=postgres;Password=$password"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connection --project $project | Out-Null

if ($LASTEXITCODE -eq 0) {
    Write-Host "Prisijungimo eilute issaugota user-secrets." -ForegroundColor Green
}
else {
    Write-Host "Nepavyko issaugoti user-secrets." -ForegroundColor Red
}
