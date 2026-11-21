# Tries the analytics endpoints. The API must be running and the sample data loaded (seed-sample-data.ps1).
# Run from the project folder (use single quotes around the password):
#   .\scripts\test-analytics.ps1 -Email "you@example.com" -Password 'your-password'

param(
    [Parameter(Mandatory = $true)][string]$Email,
    [Parameter(Mandatory = $true)][string]$Password
)

$base = "http://localhost:5000"

$login = @{ email = $Email; password = $Password } | ConvertTo-Json
$auth = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $login
$headers = @{ Authorization = "Bearer $($auth.token)" }
Write-Host "Logged in as $($auth.user.email)" -ForegroundColor Green

function Show-Status($label, [string]$url) {
    try {
        Invoke-RestMethod -Uri "$base$url" -Headers $headers | Out-Null
        Write-Host "$label -> unexpectedly succeeded" -ForegroundColor Yellow
    }
    catch {
        Write-Host "$label -> $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Cyan
    }
}

# 1. Customers compared (last 30 days)
Write-Host "`n1. Customers compared" -ForegroundColor Green
$cmp = Invoke-RestMethod -Uri "$base/api/analytics/customers" -Headers $headers
Write-Host "Period: $($cmp.period.from) to $($cmp.period.to)"
$cmp.customers | ForEach-Object {
    [pscustomobject]@{
        Customer      = $_.clientName
        Views         = $_.total.views
        Interactions  = $_.total.interactions
        EngagementPct = $_.total.engagementRate
        ViralityPct   = $_.total.viralityRate
        ViewsChange   = $_.total.viewsChangePct
        FollowersPct  = $_.total.followersGrowthPct
        RankViews     = $_.rankByViews
        RankEng       = $_.rankByEngagement
    }
} | Format-Table -AutoSize

Write-Host "Insights:" -ForegroundColor Green
$cmp.insights | ForEach-Object { Write-Host " - $_" }

# 2. Platforms of the first customer
$first = $cmp.customers[0]
Write-Host "`n2. Detail for $($first.clientName)" -ForegroundColor Green
$detail = Invoke-RestMethod -Uri "$base/api/analytics/customers/$($first.clientId)" -Headers $headers
$detail.platforms | ForEach-Object {
    [pscustomobject]@{
        Platform      = $_.platform
        Source        = $_.source
        Views         = $_.metrics.views
        EngagementPct = $_.metrics.engagementRate
        ViralityPct   = $_.metrics.viralityRate
        ViewsChange   = $_.metrics.viewsChangePct
    }
} | Format-Table -AutoSize

Write-Host "Top posts:" -ForegroundColor Green
$detail.topPosts | Format-Table platform, type, views, interactions, engagementRate -AutoSize

Write-Host "Post types:" -ForegroundColor Green
$detail.postTypes | Format-Table -AutoSize

Write-Host "Insights:" -ForegroundColor Green
$detail.insights | ForEach-Object { Write-Host " - $_" }

# 3. Time series
Write-Host "`n3. Series: daily views, TikTok, all customers (first 5 points each)" -ForegroundColor Green
$s = Invoke-RestMethod -Uri "$base/api/analytics/series?metric=views&platform=TikTok" -Headers $headers
$s.series | ForEach-Object {
    Write-Host "$($_.clientName): $($_.points.Count) points"
    $_.points | Select-Object -First 5 | Format-Table -AutoSize
}

Write-Host "Series: weekly engagement rate, 90 days" -ForegroundColor Green
$w = Invoke-RestMethod -Uri "$base/api/analytics/series?metric=engagementRate&granularity=week&from=2026-08-23&to=2026-11-21" -Headers $headers
Write-Host "Granularity: $($w.granularity), points per customer: $($w.series[0].points.Count)"

Write-Host "Series: followers" -ForegroundColor Green
$f = Invoke-RestMethod -Uri "$base/api/analytics/series?metric=followers&granularity=week" -Headers $headers
$f.series | ForEach-Object {
    $pts = $_.points
    Write-Host "$($_.clientName): $($pts[0].value) -> $($pts[$pts.Count - 1].value)"
}

# 4. Errors
Write-Host "`n4. Error checks (expected codes)" -ForegroundColor Green
Show-Status "Unknown metric (400)" "/api/analytics/series?metric=banana"
Show-Status "Bad granularity (400)" "/api/analytics/series?granularity=year"
Show-Status "Bad clientIds (400)" "/api/analytics/series?clientIds=a,b"
Show-Status "from after to (400)" "/api/analytics/customers?from=2026-11-10&to=2026-11-01"
Show-Status "Range too long (400)" "/api/analytics/customers?from=2024-01-01&to=2026-11-01"
Show-Status "Unknown customer (404)" "/api/analytics/customers/99999"

Write-Host "`nDone." -ForegroundColor Green
