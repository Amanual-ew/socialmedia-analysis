# Loads the sample data into the system: three customers (user1, user2, user3), each with
# Facebook posts, Instagram posts, TikTok daily overview and TikTok followers.
#
# The API must be running (dotnet run). Run from the project folder:
#   .\scripts\seed-sample-data.ps1 -Email "you@example.com" -Password "your-password"
#
# It is safe to run again: customers are reused and uploaded rows are updated, not duplicated.

param(
    [string]$Email = "test@example.com",
    [string]$Password = "Passw0rd!123"
)

$base = "http://localhost:5000"
$projectRoot = Split-Path -Parent $PSScriptRoot
$sampleDir = Join-Path $projectRoot "sample-data"

if (-not (Get-Command curl.exe -ErrorAction SilentlyContinue)) {
    Write-Host "curl.exe was not found. It comes with Windows 10 and 11." -ForegroundColor Red
    exit 1
}

# Log in
$login = @{ email = $Email; password = $Password } | ConvertTo-Json
$auth = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $login
$headers = @{ Authorization = "Bearer $($auth.token)" }
Write-Host "Logged in as $($auth.user.email)" -ForegroundColor Green

function Get-OrCreateClient([string]$name) {
    $clients = Invoke-RestMethod -Uri "$base/api/clients" -Headers $headers
    $existing = $clients | Where-Object { $_.name -eq $name } | Select-Object -First 1

    if ($existing) {
        return $existing
    }

    $body = @{ name = $name; industry = "Sample data" } | ConvertTo-Json
    return Invoke-RestMethod -Method Post -Uri "$base/api/clients" -Headers $headers -ContentType "application/json" -Body $body
}

function Send-Csv($clientId, [string]$platform, [string]$path) {
    $raw = & curl.exe -s -X POST "$base/api/uploads" `
        -H "Authorization: Bearer $($auth.token)" `
        -F "clientId=$clientId" `
        -F "platform=$platform" `
        -F "file=@$path;type=text/csv"

    $text = ($raw -join "")

    try {
        return $text | ConvertFrom-Json
    }
    catch {
        return [pscustomobject]@{ title = "Unreadable response"; detail = $text }
    }
}

$plan = @(
    @{ Platform = "Facebook"; Pattern = "facebook-posts-{0}.csv" },
    @{ Platform = "Instagram"; Pattern = "instagram-posts-{0}.csv" },
    @{ Platform = "TikTok"; Pattern = "tiktok-overview-{0}.csv" },
    @{ Platform = "TikTok"; Pattern = "tiktok-followers-{0}.csv" }
)

foreach ($customer in @("user1", "user2", "user3")) {
    $client = Get-OrCreateClient $customer
    Write-Host "`n$customer (client id $($client.id))" -ForegroundColor Green

    foreach ($step in $plan) {
        $file = $step.Pattern -f $customer
        $path = Join-Path $sampleDir $file
        $r = Send-Csv $client.id $step.Platform $path

        if ($r.kind) {
            Write-Host ("  {0,-9} {1,-30} {2,-6} {3} imported, {4} skipped" -f $step.Platform, $file, $r.kind, $r.rowsImported, $r.rowsSkipped)
        }
        else {
            Write-Host "  $($step.Platform) $file FAILED: $($r.title) - $($r.detail)" -ForegroundColor Red
        }
    }
}

Write-Host "`nDone. Check the accounts and uploads:" -ForegroundColor Green
Invoke-RestMethod -Uri "$base/api/accounts" -Headers $headers | Format-Table id, clientName, platform, accountName
