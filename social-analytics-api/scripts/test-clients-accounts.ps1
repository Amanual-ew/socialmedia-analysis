# Tests the clients and accounts API. The API must be running (dotnet run) and your account must exist.
# Run from the project folder:
#   .\scripts\test-clients-accounts.ps1 -Email "you@example.com" -Password "your-password"
# With no parameters it uses the old test account test@example.com.

param(
    [string]$Email = "test@example.com",
    [string]$Password = "Passw0rd!123"
)

$base = "http://localhost:5000"

function Show-Status($label, [scriptblock]$call) {
    try {
        & $call | Out-Null
        Write-Host "$label -> unexpectedly succeeded" -ForegroundColor Yellow
    }
    catch {
        Write-Host "$label -> $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Cyan
    }
}

# 1. Log in
$login = @{ email = $Email; password = $Password } | ConvertTo-Json
$auth = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $login
$headers = @{ Authorization = "Bearer $($auth.token)" }
Write-Host "Logged in as $($auth.user.email)" -ForegroundColor Green

# 2. Create a client
Write-Host "`nCreate client" -ForegroundColor Green
$name = "Cafe Addis " + (Get-Random -Maximum 9999)
$clientBody = @{ name = $name; industry = "Food and drink" } | ConvertTo-Json
$client = Invoke-RestMethod -Method Post -Uri "$base/api/clients" -Headers $headers -ContentType "application/json" -Body $clientBody
$client | Format-List

# 3. Add accounts on three platforms
Write-Host "Add accounts" -ForegroundColor Green
foreach ($platform in @("Instagram", "TikTok", "Facebook")) {
    $accBody = @{ clientId = $client.id; platform = $platform; accountName = "@cafe_addis" } | ConvertTo-Json
    Invoke-RestMethod -Method Post -Uri "$base/api/accounts" -Headers $headers -ContentType "application/json" -Body $accBody | Format-List
}

# 4. Read back
Write-Host "Client with its accounts" -ForegroundColor Green
$detail = Invoke-RestMethod -Uri "$base/api/clients/$($client.id)" -Headers $headers
$detail | Format-List
$detail.accounts | Format-Table id, platform, accountName

Write-Host "All clients" -ForegroundColor Green
Invoke-RestMethod -Uri "$base/api/clients" -Headers $headers | Format-Table id, name, industry, accountCount

# 5. Things that should fail
Write-Host "`nExpected errors" -ForegroundColor Green
$dupAcc = @{ clientId = $client.id; platform = "Instagram"; accountName = "CAFE_ADDIS" } | ConvertTo-Json
Show-Status "Duplicate account (expect 409)" { Invoke-RestMethod -Method Post -Uri "$base/api/accounts" -Headers $headers -ContentType "application/json" -Body $dupAcc }

Show-Status "Duplicate client name (expect 409)" { Invoke-RestMethod -Method Post -Uri "$base/api/clients" -Headers $headers -ContentType "application/json" -Body $clientBody }

$badPlatform = @{ clientId = $client.id; platform = "Myspace"; accountName = "x" } | ConvertTo-Json
Show-Status "Unknown platform (expect 400)" { Invoke-RestMethod -Method Post -Uri "$base/api/accounts" -Headers $headers -ContentType "application/json" -Body $badPlatform }

$wrongClient = @{ clientId = 999999; platform = "Instagram"; accountName = "x" } | ConvertTo-Json
Show-Status "Client that is not yours (expect 404)" { Invoke-RestMethod -Method Post -Uri "$base/api/accounts" -Headers $headers -ContentType "application/json" -Body $wrongClient }

Show-Status "No token (expect 401)" { Invoke-RestMethod -Uri "$base/api/clients" }

# 6. Clean up what this script created
Write-Host "`nClean up" -ForegroundColor Green
Invoke-RestMethod -Method Delete -Uri "$base/api/clients/$($client.id)" -Headers $headers
Show-Status "Client after delete (expect 404)" { Invoke-RestMethod -Uri "$base/api/clients/$($client.id)" -Headers $headers }
