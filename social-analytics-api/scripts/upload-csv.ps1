# Uploads one CSV file for a customer and platform, and shows what the importer made of it.
# Use this for your real exports until the dashboard has an upload page.
#
# The API must be running (dotnet run). Examples, from the project folder:
#   .\scripts\upload-csv.ps1 -Customer user1 -Platform TikTok -File "C:\Downloads\Overview.csv" -Email "you@example.com" -Password "your-password"
#   .\scripts\upload-csv.ps1 -Customer user1 -Platform Instagram -File ".\sample-data\instagram-posts-user1.csv"
#
# The customer is created if it does not exist yet.
# The Platform is Facebook, Instagram or TikTok.

param(
    [Parameter(Mandatory = $true)][string]$Customer,
    [Parameter(Mandatory = $true)][ValidateSet("Facebook", "Instagram", "TikTok")][string]$Platform,
    [Parameter(Mandatory = $true)][string]$File,
    [string]$AccountName = "",
    [string]$Email = "test@example.com",
    [string]$Password = "Passw0rd!123"
)

$base = "http://localhost:5000"

if (-not (Test-Path $File)) {
    Write-Host "File not found: $File" -ForegroundColor Red
    exit 1
}

$path = (Resolve-Path $File).Path

$login = @{ email = $Email; password = $Password } | ConvertTo-Json
$auth = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $login
$headers = @{ Authorization = "Bearer $($auth.token)" }

# Find or create the customer
$clients = Invoke-RestMethod -Uri "$base/api/clients" -Headers $headers
$client = $clients | Where-Object { $_.name -eq $Customer } | Select-Object -First 1

if (-not $client) {
    $body = @{ name = $Customer } | ConvertTo-Json
    $client = Invoke-RestMethod -Method Post -Uri "$base/api/clients" -Headers $headers -ContentType "application/json" -Body $body
    Write-Host "Created customer $Customer (id $($client.id))" -ForegroundColor Green
}

$curlArgs = @(
    "-s", "-X", "POST", "$base/api/uploads",
    "-H", "Authorization: Bearer $($auth.token)",
    "-F", "clientId=$($client.id)",
    "-F", "platform=$Platform",
    "-F", "file=@$path;type=text/csv"
)

if ($AccountName -ne "") {
    $curlArgs += @("-F", "accountName=$AccountName")
}

$raw = & curl.exe @curlArgs
$text = ($raw -join "")

try {
    $r = $text | ConvertFrom-Json
}
catch {
    Write-Host "Unreadable response from the API:" -ForegroundColor Red
    Write-Host $text
    exit 1
}

if (-not $r.kind) {
    Write-Host "Upload failed: $($r.title)" -ForegroundColor Red
    Write-Host $r.detail
    exit 1
}

Write-Host "`nUpload OK" -ForegroundColor Green
Write-Host "  Account:        $($r.accountName) (id $($r.accountId))$(if ($r.accountCreated) { ' - created' })"
Write-Host "  Kind of file:   $($r.kind)"
Write-Host "  Rows read:      $($r.rowsRead)"
Write-Host "  Rows imported:  $($r.rowsImported)  (new: $($r.inserted), updated: $($r.updated))"
Write-Host "  Rows skipped:   $($r.rowsSkipped)"

if ($r.warnings -and $r.warnings.Count -gt 0) {
    Write-Host "`nWarnings:" -ForegroundColor Yellow
    $r.warnings | ForEach-Object { Write-Host "  $_" }
}

if ($r.ignoredColumns -and $r.ignoredColumns.Count -gt 0) {
    Write-Host "`nColumns in the file that were not used:" -ForegroundColor Yellow
    Write-Host "  $($r.ignoredColumns -join ', ')"
}
