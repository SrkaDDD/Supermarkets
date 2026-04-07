# ============================================================
# SUPERMARKETS.Admin - IIS Setup Script
# Pokreni kao Administrator
# ============================================================

Import-Module WebAdministration

$siteName   = "supermarkets-admin"
$poolName   = "supermarkets-admin"
$physPath   = "C:\inetpub\wwwroot\supermarkets-admin"
$domain     = "admin.napopustu.me"
$port       = 80

Write-Host "`n[1/4] Kreiram App Pool..." -ForegroundColor Cyan

if (Test-Path "IIS:\AppPools\$poolName") {
    Write-Host "  App Pool '$poolName' vec postoji, preskacam." -ForegroundColor Yellow
} else {
    New-WebAppPool -Name $poolName
    Set-ItemProperty "IIS:\AppPools\$poolName" -Name managedRuntimeVersion -Value ""  # No Managed Code (ASP.NET Core)
    Set-ItemProperty "IIS:\AppPools\$poolName" -Name startMode -Value "AlwaysRunning"
    Set-ItemProperty "IIS:\AppPools\$poolName" -Name processModel.idleTimeout -Value "00:00:00"
    Write-Host "  App Pool kreiran (No Managed Code)." -ForegroundColor Green
}

Write-Host "`n[2/4] Kreiram IIS Site..." -ForegroundColor Cyan

if (Get-Website -Name $siteName -ErrorAction SilentlyContinue) {
    Write-Host "  Site '$siteName' vec postoji, preskacam." -ForegroundColor Yellow
} else {
    New-Website -Name $siteName `
                -PhysicalPath $physPath `
                -ApplicationPool $poolName `
                -HostHeader $domain `
                -Port $port
    Write-Host "  Site kreiran: http://$domain" -ForegroundColor Green
}

Write-Host "`n[3/4] Startujem site i pool..." -ForegroundColor Cyan
Start-WebAppPool -Name $poolName
Start-Website -Name $siteName
Write-Host "  Site aktivan." -ForegroundColor Green

Write-Host "`n[4/4] Pokrenuti win-acme za SSL cert..." -ForegroundColor Cyan

$wacsPath = "C:\win-acme\wacs.exe"

Write-Host "  win-acme: $wacsPath" -ForegroundColor Green
Write-Host "  Pokrecemo SSL za $domain..." -ForegroundColor Cyan
$siteId = (Get-Website -Name $siteName).id
& $wacsPath --source iis --host $domain --siteid $siteId --installation iis --emailaddress "srkankaludan@gmail.com" --accepttos

Write-Host "`n================================" -ForegroundColor Green
Write-Host " Setup zavrsen!" -ForegroundColor Green
Write-Host " Site: http://$domain" -ForegroundColor Green
Write-Host " Files: $physPath" -ForegroundColor Green
Write-Host "================================`n" -ForegroundColor Green
