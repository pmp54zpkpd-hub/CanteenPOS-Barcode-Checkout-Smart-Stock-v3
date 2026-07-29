# Kantin baslat — Cursor ile ayni guvenilir yol (HTTPS kamera + asset bekleme)
$ErrorActionPreference = 'Continue'
$Root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path (Join-Path $Root 'src\KantinOtomasyon.API'))) {
    $Root = Split-Path -Parent $PSScriptRoot
}

$ApiDir = Join-Path $Root 'src\KantinOtomasyon.API'
$WebDir = Join-Path $Root 'src\KantinOtomasyon.Web'
$Durdur = Join-Path $Root 'scripts\durdur.ps1'
$Pfx = Join-Path $WebDir 'certs\kantin.pfx'

Write-Host ''
Write-Host ' Kantin baslatiliyor...'
Write-Host ' Iki siyah pencereyi KAPATMA.'
Write-Host ''

if (Test-Path $Durdur) {
    & $Durdur | Out-Null
    Start-Sleep -Seconds 2
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'HATA: dotnet bulunamadi.' -ForegroundColor Red
    Read-Host 'Enter'
    exit 1
}

# API
Start-Process -FilePath 'cmd.exe' `
    -ArgumentList '/k', 'title Kantin API & echo === KANTIN API (5027) === & dotnet run --launch-profile http' `
    -WorkingDirectory $ApiDir -WindowStyle Normal

Start-Sleep -Seconds 3

# Web: Cursor gibi https profili (5011 + 7159)
$webArgs = '/k title Kantin Web & set ASPNETCORE_ENVIRONMENT=Development & echo === KANTIN WEB === & dotnet run --launch-profile https'
Start-Process -FilePath 'cmd.exe' -ArgumentList $webArgs -WorkingDirectory $WebDir -WindowStyle Normal

# Self-signed HTTPS icin dogrulama gevset (sadece bu script)
try {
    add-type @"
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
public static class KantinCert {
  public static void Bypass() {
    ServicePointManager.ServerCertificateValidationCallback =
      delegate { return true; };
  }
}
"@ -ErrorAction SilentlyContinue
    [KantinCert]::Bypass()
} catch { }

function Test-Url([string]$url) {
    try {
        $r = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 3
        return ($r.StatusCode -ge 200 -and $r.StatusCode -lt 500)
    } catch { return $false }
}

Write-Host ' Servisler derleniyor (ilk sefer uzun surebilir)...'
$apiOk = $false
$httpOk = $false
$httpsOk = $false
$camOk = $false

for ($i = 1; $i -le 90; $i++) {
    if (-not $apiOk) { $apiOk = Test-Url 'http://127.0.0.1:5027/api/Categories' }
    if (-not $httpOk) { $httpOk = Test-Url 'http://127.0.0.1:5011/' }
    if (-not $httpsOk) { $httpsOk = Test-Url 'https://127.0.0.1:7159/' }

    # Kamera JS dosyalari gercekten geliyor mu?
    if ($httpOk -and -not $camOk) {
        $camOk = (Test-Url 'http://127.0.0.1:5011/js/camera.js') -and `
                 (Test-Url 'http://127.0.0.1:5011/lib/html5-qrcode/html5-qrcode.min.js') -and `
                 (Test-Url 'http://127.0.0.1:5011/api/Categories')
    }

    if ($apiOk -and $httpOk -and $camOk) { break }

    Write-Host ("  ... {0}/90  API={1} HTTP={2} HTTPS={3} CAMJS={4}" -f $i, $apiOk, $httpOk, $httpsOk, $camOk)
    Start-Sleep -Seconds 2
}

# Kamera icin HTTPS tercih (Cursor gibi); yoksa HTTP localhost
$openUrl = 'http://127.0.0.1:5011/Pos'
if ($httpsOk -or (Test-Path $Pfx)) {
    if (Test-Url 'https://127.0.0.1:7159/Pos') {
        $openUrl = 'https://127.0.0.1:7159/Pos'
    }
}

if ($apiOk -and $httpOk -and $camOk) {
    Write-Host ' Hazir. Tarayici aciliyor (kamera icin bu adres).' -ForegroundColor Green
} else {
    Write-Host ' UYARI: Tam hazir degil; yine de aciliyor.' -ForegroundColor Yellow
}

Write-Host " Acilan: $openUrl"
Start-Process $openUrl

Write-Host ''
Write-Host ' PC kamera:  https://127.0.0.1:7159/Pos   (sertifika uyarisinda Ileri/Devam)'
Write-Host ' PC yedek:   http://127.0.0.1:5011/Pos'
Write-Host ' Telefon:    https://<PC-IP>:7159/Pos'
Write-Host ' Durdur:     Kantin Durdur'
Write-Host ''
Write-Host ' Not: Cursor kapali olsa da bu pencereler acik kalmali.'
Write-Host ''
Read-Host 'Bu pencereyi Enter ile kapatabilirsin'
