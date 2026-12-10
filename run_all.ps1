# SafeGo - start the backend and the Expo app in separate windows.
# The laptop LAN IP is printed so the phone knows which API to call.
# Python is NOT started automatically; the command is printed at the end.

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host ''
Write-Host 'SafeGo - starting backend and mobile app' -ForegroundColor Cyan
Write-Host ''

# Find the LAN IPv4 address (skip loopback and link-local addresses).
$lanIp = $null
try {
    $lanIp = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
        Where-Object {
            $_.IPAddress -notlike '127.*' -and
            $_.IPAddress -notlike '169.254.*' -and
            $_.PrefixOrigin -ne 'WellKnown'
        } |
        Sort-Object InterfaceMetric |
        Select-Object -First 1 -ExpandProperty IPAddress
} catch {
    $lanIp = $null
}

if (-not $lanIp) { $lanIp = 'YOUR-LAN-IP' }

Write-Host "Laptop LAN IP: $lanIp" -ForegroundColor Green
Write-Host "Put this in mobile/.env: EXPO_PUBLIC_API_URL=http://$lanIp`:5000" -ForegroundColor Yellow
Write-Host ''

# Terminal 1: backend (Swagger at http://localhost:5000/swagger).
Start-Process powershell -ArgumentList @(
    '-NoExit',
    '-Command',
    "Set-Location '$root\backend'; dotnet run --project src/SafeGo.Api"
)

# Terminal 2: Expo app (scan the QR code with Expo Go).
Start-Process powershell -ArgumentList @(
    '-NoExit',
    '-Command',
    "Set-Location '$root\mobile'; npx expo start"
)

Write-Host 'Backend and Expo are starting in two new windows.' -ForegroundColor Cyan
Write-Host ''
Write-Host 'Analysis (run when you need fresh charts):' -ForegroundColor Cyan
Write-Host "  cd '$root\analysis'"
Write-Host '  pip install -r requirements.txt'
Write-Host '  python run_analysis.py'
Write-Host ''
