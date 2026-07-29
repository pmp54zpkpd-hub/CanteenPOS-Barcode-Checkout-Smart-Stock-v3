# Kantin API/Web portlarini guvenli kapat (projeyi bozmaz)
$ports = @(5027, 5011, 7159)
foreach ($port in $ports) {
    try {
        $conns = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
        foreach ($c in $conns) {
            $procId = $c.OwningProcess
            if ($procId -and $procId -ne 0) {
                Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
                Write-Host "Port $port (PID $procId) kapatildi."
            }
        }
    } catch { }
}

Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -match 'KantinOtomasyon\.(API|Web)' } |
    ForEach-Object {
        Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue
        Write-Host "dotnet Kantin sureci kapatildi (PID $($_.ProcessId))."
    }

Get-Process -Name "KantinOtomasyon.API","KantinOtomasyon.Web" -ErrorAction SilentlyContinue |
    ForEach-Object {
        Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
        Write-Host "$($_.ProcessName) kapatildi."
    }

Write-Host "Tamam."
