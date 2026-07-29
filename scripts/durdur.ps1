# Kantin API/Web duzgun kapat (port + surec + cmd pencereleri)
$ErrorActionPreference = 'SilentlyContinue'

function Stop-Tree($procId) {
    if (-not $procId -or $procId -eq 0) { return }
    Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ParentProcessId -eq $procId } |
        ForEach-Object { Stop-Tree $_.ProcessId }
    Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
}

$ports = @(5027, 5011, 7159)
foreach ($port in $ports) {
    $conns = Get-NetTCPConnection -LocalPort $port -State Listen,Established -ErrorAction SilentlyContinue
    foreach ($c in $conns) {
        $procId = $c.OwningProcess
        if ($procId -and $procId -ne 0) {
            Stop-Tree $procId
            Write-Host "Port $port kapatildi (PID $procId)."
        }
    }
}

Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -match 'KantinOtomasyon\.(API|Web)' } |
    ForEach-Object {
        Stop-Tree $_.ProcessId
        Write-Host "dotnet kapatildi (PID $($_.ProcessId))."
    }

Get-Process -Name 'KantinOtomasyon.API','KantinOtomasyon.Web' -ErrorAction SilentlyContinue |
    ForEach-Object {
        Stop-Tree $_.Id
        Write-Host "$($_.ProcessName) kapatildi."
    }

Get-Process -Name cmd -ErrorAction SilentlyContinue | Where-Object {
    $_.MainWindowTitle -match 'Kantin API|Kantin Web|Kantin - Baslat|Kantin - Durdur'
} | ForEach-Object {
    Stop-Tree $_.Id
}

# TIME_WAIT / kilit icin kisa bekle
Start-Sleep -Seconds 2
Write-Host 'Kantin kapandi.'
