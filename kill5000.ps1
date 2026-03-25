$conns = Get-NetTCPConnection -LocalPort 5000 -ErrorAction SilentlyContinue
$pids = $conns.OwningProcess | Sort-Object -Unique
foreach ($p in $pids) {
    if ($p -gt 4) {
        Write-Host "Killing PID $p"
        Stop-Process -Id $p -Force -ErrorAction SilentlyContinue
    }
}
Start-Sleep 3
$remaining = Get-NetTCPConnection -LocalPort 5000 -ErrorAction SilentlyContinue
if ($remaining) {
    Write-Host "Still in use by: $($remaining.OwningProcess)"
} else {
    Write-Host "Port 5000 is now free"
}
