[CmdletBinding()]
param(
    [int]$Port = 53197,
    [ValidateSet('Normal', 'EmptyVehicleList', 'ActionLoadFailure', 'PrintFailure')]
    [string]$Scenario = 'Normal'
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceApp = Join-Path $repoRoot 'bin\Debug'
$appExe = Join-Path $sourceApp 'CarWash.exe'
$configPath = Join-Path $sourceApp 'CarWash.exe.config'
if (-not (Test-Path -LiteralPath $appExe) -or -not (Test-Path -LiteralPath $configPath)) {
    throw "Build the desktop app first; expected '$appExe' and its config."
}

$windowsPowerShell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path -LiteralPath $windowsPowerShell)) { throw 'Windows PowerShell 5.1 is required for the local HttpListener and PrintDocument harness.' }

$runRoot = Join-Path $env:LOCALAPPDATA ('CarWash\DashboardAcceptance\run-' + [DateTime]::Now.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$appCopy = Join-Path $runRoot 'App'
New-Item -ItemType Directory -Force $appCopy | Out-Null
Copy-Item -Path (Join-Path $sourceApp '*') -Destination $appCopy -Recurse -Force

$isolatedConfig = Join-Path $appCopy 'CarWash.exe.config'
[xml]$config = Get-Content -LiteralPath $isolatedConfig -Raw
$settings = $config.SelectSingleNode('/configuration/appSettings')
foreach ($setting in @(
    @{ Key = 'ApiBaseUrl'; Value = "http://127.0.0.1:$Port" },
    @{ Key = 'ApiIgnorarSSL'; Value = 'false' },
    @{ Key = 'NameLDB'; Value = (Join-Path $runRoot 'isolated-local.db') }
)) {
    $node = $settings.SelectSingleNode("add[@key='$($setting.Key)']")
    if ($null -eq $node) { throw "App setting '$($setting.Key)' was not found in the copied config." }
    $node.SetAttribute('value', $setting.Value)
}
$config.Save($isolatedConfig)

$mockScript = Join-Path $PSScriptRoot 'MockApi.ps1'
$fixturePath = Join-Path $PSScriptRoot 'fixtures.json'
$mockArgs = '-NoProfile -ExecutionPolicy Bypass -File "{0}" -Port {1} -FixturePath "{2}" -RunRoot "{3}" -Scenario "{4}"' -f $mockScript, $Port, $fixturePath, $runRoot, $Scenario
$server = $null
$app = $null
try {
    $server = Start-Process -FilePath $windowsPowerShell -ArgumentList $mockArgs -PassThru -WindowStyle Hidden
    $ready = $false
    for ($attempt = 0; $attempt -lt 100; $attempt++) {
        if ($server.HasExited) { throw "Local mock exited early with code $($server.ExitCode)." }
        $client = New-Object System.Net.Sockets.TcpClient
        try {
            $connect = $client.BeginConnect('127.0.0.1', $Port, $null, $null)
            if ($connect.AsyncWaitHandle.WaitOne(100)) {
                $client.EndConnect($connect)
                $ready = $true
                break
            }
        }
        catch { }
        finally { $client.Close() }
        Start-Sleep -Milliseconds 100
    }
    if (-not $ready) { throw "Local mock did not start on 127.0.0.1:$Port. No production service was contacted." }

    $serviceProbe = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/Servicios/ServiciosPorTurno?idTurno=104" -TimeoutSec 5
    if ($serviceProbe -isnot [System.Array]) { $serviceProbe = @($serviceProbe) }
    if ($serviceProbe.Count -lt 1 -or [long]$serviceProbe[0].IdTurnoServicio -le 0) {
        throw "The listener on port $Port does not provide turn-service IDs. Close any stale harness and retry with another local port."
    }
    $vehicleProbe = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/Turnos/VehiculosEnProceso" -TimeoutSec 5
    if ($vehicleProbe -isnot [System.Array]) { $vehicleProbe = @($vehicleProbe) }
    $layoutFixture = $vehicleProbe | Where-Object { [int]$_.IdTurno -eq 412 } | Select-Object -First 1
    if ($vehicleProbe.Count -lt 4 -or $null -eq $layoutFixture) {
        throw "The listener on port $Port does not provide all four visual layout fixtures. Close any stale harness and retry with another local port."
    }
    $historyProbe = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/TurnoServicios/Cancelaciones?page=1&pageSize=1" -TimeoutSec 5
    if ($null -eq $historyProbe -or $historyProbe.Page -ne 1 -or $null -eq $historyProbe.Items) {
        throw "The listener on port $Port does not provide the turn-cancellation history contract. Close any stale harness and retry with another local port."
    }

    Write-Host 'Local mock is listening only on 127.0.0.1.' -ForegroundColor Green
    Write-Host "Acceptance scenario: $Scenario"
    Write-Host "Synthetic fixtures: $fixturePath"
    Write-Host "Isolated app copy: $appCopy"
    Write-Host "Isolated SQLite path: $(Join-Path $runRoot 'isolated-local.db')"
    Write-Host "Mock request log: $(Join-Path $runRoot 'mock-api-events.log')"
    Write-Host "Test PDF output: $(Join-Path $runRoot 'prints')"
    Write-Host 'Use only synthetic values. Cancel message dialogs; do not activate any WhatsApp link.'

    $app = Start-Process -FilePath (Join-Path $appCopy 'CarWash.exe') -WorkingDirectory $appCopy -PassThru
    $app.WaitForExit()
    Write-Host "Acceptance app exited with code $($app.ExitCode)."
}
finally {
    if ($app -and -not $app.HasExited) { Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue }
    if ($server -and -not $server.HasExited) { Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue }
}
