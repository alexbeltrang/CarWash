param(
    [Parameter(Mandatory = $true)][int]$Port,
    [Parameter(Mandatory = $true)][string]$FixturePath,
    [Parameter(Mandatory = $true)][string]$RunRoot,
    [ValidateSet('Normal', 'EmptyVehicleList', 'ActionLoadFailure', 'PrintFailure')]
    [string]$Scenario = 'Normal'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

$fixture = Get-Content -LiteralPath $FixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
$vehicles = @($fixture.vehicles)
$operators = @($fixture.operators)
$services = @($fixture.services)
$turnCancellationHistory = New-Object System.Collections.ArrayList
$cancelledTurnIds = New-Object System.Collections.ArrayList
$nextCancellationId = 1
$cashRevision = 1
$entryOperations = @{}
$eventPath = Join-Path $RunRoot 'mock-api-events.log'
$printRoot = Join-Path $RunRoot 'prints'
New-Item -ItemType Directory -Force $printRoot | Out-Null

function Write-Event([string]$Kind, [string]$Path) {
    $entry = '{0:o} {1} {2}' -f [DateTimeOffset]::Now, $Kind, $Path
    Add-Content -LiteralPath $eventPath -Value $entry -Encoding UTF8
}

function Write-Json($Context, [int]$Status, $Body) {
    $Context.Response.StatusCode = $Status
    if ($Status -eq 204) {
        $Context.Response.Close()
        return
    }
    $json = ConvertTo-Json -InputObject $Body -Depth 24 -Compress
    $bytes = [Text.Encoding]::UTF8.GetBytes($json)
    $Context.Response.ContentType = 'application/json; charset=utf-8'
    $Context.Response.ContentLength64 = $bytes.Length
    $Context.Response.OutputStream.Write($bytes, 0, $bytes.Length)
    $Context.Response.Close()
}

function Find-Vehicle([int]$Id) {
    return $vehicles | Where-Object { [int]$_.IdTurno -eq $Id } | Select-Object -First 1
}

function Get-Turn([int]$Id) {
    $item = Find-Vehicle $Id
    if ($null -eq $item) { return $null }
    return [ordered]@{
        IdTurno = $item.IdTurno
        Placa = $item.Placa
        NombreCliente = $item.NombreCliente
        NumeroCelular = $item.NumeroCelular
        CorreoElectronico = $item.CorreoElectronico
        Marca = $item.Marca
        Observaciones = $item.Observaciones
        IdTipoVehiculo = $item.IdTipoVehiculo
        Valor = $item.Valor
        ValorBaseComision = $item.ValorBaseComision
        FechaHoraIngreso = '2026-11-25T09:15:00'
        idCajaDiaria = 1
    }
}

function Get-TurnServices([int]$Id) {
    $item = Find-Vehicle $Id
    if ($null -eq $item -or $cancelledTurnIds -contains $Id) { return @() }
    $ids = @($item.SelectedServiceIds | ForEach-Object { [int]$_ })
    return @($services | Where-Object {
        $serviceId = [int]$_.idServicio
        $ids -contains $serviceId
    } | ForEach-Object {
        [ordered]@{
            IdTurnoServicio = [long]($Id * 100000 + [int]$_.idServicio)
            idServicio = $_.idServicio
            Nombre = $_.Nombre
            Precio = $_.precio
            PrecioBaseComision = $_.precioBaseComision
        }
    })
}

function Get-Receipt([int]$Id) {
    $item = Find-Vehicle $Id
    if ($null -eq $item) { return $null }
    $list = @(Get-TurnServices $Id | ForEach-Object { [ordered]@{ Nombre = $_.Nombre; Precio = $_.Precio } })
    if ($list.Count -eq 0) { $list = @([ordered]@{ Nombre = 'Servicio sintético de prueba'; Precio = 0 }) }
    return [ordered]@{
        IdTurno = $Id
        Codigo = ('A1B2C3D40000{0:X4}' -f $Id)
        Placa = $item.Placa
        Marca = $item.Marca
        Cliente = $item.NombreCliente
        FechaIngreso = '2026-11-25T09:15:00-05:00'
        Total = $item.Valor
        Servicios = $list
        EntregadoEn = $null
        EntregadoPor = $null
    }
}

function Send-TestPdf([int]$Id) {
    $printerName = 'Microsoft Print to PDF'
    if (-not [System.Drawing.Printing.PrinterSettings]::InstalledPrinters.Contains($printerName)) {
        throw "Virtual printer '$printerName' is not installed. No printer was substituted."
    }

    $item = Find-Vehicle $Id
    if ($null -eq $item) { throw 'Synthetic turn not found.' }
    $fileName = 'mock-entry-{0}-{1}.pdf' -f $Id, [DateTime]::Now.ToString('yyyyMMdd-HHmmssfff')
    $filePath = Join-Path $printRoot $fileName
    $document = New-Object System.Drawing.Printing.PrintDocument
    try {
        $document.DocumentName = "Local mock entry ticket $Id"
        $document.PrinterSettings.PrinterName = $printerName
        $document.PrinterSettings.PrintToFile = $true
        $document.PrinterSettings.PrintFileName = $filePath
        $lines = [string[]]@(
            'CARWASH - LOCAL MOCK ONLY',
            'SYNTHETIC ENTRY TICKET',
            "Turno: $($item.IdTurno)",
            "Placa: $($item.Placa)",
            "Vehiculo: $($item.Marca)",
            "Contacto ficticio: $($item.NombreCliente)",
            "Operario ficticio: $($item.OperadorAsignado)",
            "Servicios: $((Get-TurnServices $Id | ForEach-Object { $_.Nombre }) -join ', ')",
            "Total sintetico: $($item.Valor)",
            'No corresponde a una transaccion real.'
        )
        $handler = [System.Drawing.Printing.PrintPageEventHandler] {
            param($sender, $page)
            $font = New-Object System.Drawing.Font('Arial', 12)
            $bold = New-Object System.Drawing.Font('Arial', 14, [System.Drawing.FontStyle]::Bold)
            $brush = [System.Drawing.Brushes]::Black
            $y = 40
            $page.Graphics.DrawString($lines[0], $bold, $brush, 40, $y)
            $y += 36
            foreach ($line in $lines | Select-Object -Skip 1) {
                $page.Graphics.DrawString($line, $font, $brush, 40, $y)
                $y += 26
            }
            $font.Dispose()
            $bold.Dispose()
            $page.HasMorePages = $false
        }.GetNewClosure()
        $document.add_PrintPage($handler)
        $document.Print()
    }
    finally {
        $document.Dispose()
    }

    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while (-not (Test-Path -LiteralPath $filePath) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $filePath)) { throw 'Microsoft Print to PDF did not produce the configured local output file.' }
    return $filePath
}

$listener = New-Object Net.HttpListener
$listener.Prefixes.Add("http://127.0.0.1:$Port/")
$listener.Start()
Write-Event 'started-loopback-only' "127.0.0.1:$Port"
Write-Event 'scenario' $Scenario

try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $method = $context.Request.HttpMethod.ToUpperInvariant()
        $path = $context.Request.Url.AbsolutePath.TrimEnd('/')
        if ([string]::IsNullOrWhiteSpace($path)) { $path = '/' }
        $query = [System.Web.HttpUtility]::ParseQueryString($context.Request.Url.Query)
        try {
            if ($method -eq 'POST' -and $path -ieq '/api/auth/login') {
                Write-Event 'synthetic-login' $path
                $token = [Convert]::ToBase64String([byte[]](0..31)).TrimEnd('=').Replace('+', '-').Replace('/', '_')
                Write-Json $context 200 ([ordered]@{
                    EsValido = $true; Respuesta = 'Sesión local de aceptación (datos sintéticos).'
                    AccessToken = $token; TokenType = 'Bearer'; ExpiresAt = [DateTimeOffset]::Now.AddHours(1)
                    IdleTimeoutSeconds = 3600
                    Usuario = [ordered]@{ IdUser = 9001; DisplayName = 'Usuario de prueba local'; Email = 'local-mock@example.invalid'; PerfilId = 1; EsAdministrador = $true }
                })
                continue
            }

            if ($method -eq 'POST' -and $path -ieq '/api/Auth/logout') {
                Write-Event 'local-logout' $path
                Write-Json $context 204 $null
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Empresa') {
                Write-Event 'empty-company-fixture' $path
                Write-Json $context 204 $null
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Turnos/VehiculosEnProceso') {
                if ($Scenario -eq 'EmptyVehicleList') {
                    Write-Event 'synthetic-empty-vehicle-list' $path
                    Write-Json $context 200 @()
                }
                else {
                    Write-Event 'fixture-read' $path
                    Write-Json $context 200 @($vehicles | Where-Object {
                        $cancelledTurnIds -notcontains [int]$_.IdTurno
                    })
                }
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Turnos/GetallActivos') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 @($vehicles |
                    Where-Object { $cancelledTurnIds -notcontains [int]$_.IdTurno } |
                    ForEach-Object { [ordered]@{ IdTurno = $_.IdTurno } })
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Turnos/DashboardOperadores') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 @($vehicles | Where-Object { $_.idOperario } | ForEach-Object {
                    [ordered]@{ NombreOperador = $_.OperadorAsignado; Placa = $_.Placa; FechaInicio = '2026-11-25T09:15:00'; MinutosTranscurridos = 35 }
                })
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/TipoVehiculo/GetAll') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 @($fixture.vehicleTypes)
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Servicios/GetListaCompletaServicios') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 $services
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Operarios/OperadoresDisponibles') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 $operators
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/FormaPago/GetAll') {
                Write-Event 'fixture-read' $path
                Write-Json $context 200 @(
                    [ordered]@{ IdFormaPago = 1; Nombre = 'EFECTIVO' },
                    [ordered]@{ IdFormaPago = 2; Nombre = 'TRANSFERENCIA' },
                    [ordered]@{ IdFormaPago = 3; Nombre = 'DATAFONO' },
                    [ordered]@{ IdFormaPago = 4; Nombre = 'CREDITO' }
                )
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/CajaDiaria/getCajaActiva') {
                Write-Event 'synthetic-cashbox-read' $path
                Write-Json $context 200 ([ordered]@{ idCaja = 1; FechaApertura = '2026-11-25T08:00:00'; MontoInicial = 0; Estado = $true })
                continue
            }

            if ($method -eq 'GET' -and $path -match '^/api/CajaDiaria/1/resumen$') {
                Write-Event 'synthetic-cashbox-read' $path
                Write-Json $context 200 ([ordered]@{ IdCaja = 1; Estado = 'ABIERTA'; Revision = $cashRevision; ResumenToken = ('0' * 64); Apertura = 0; CobrosPorMedio = @(); CreditoPendiente = 0; GastosPorMedio = @(); ValesPorMedio = @(); EfectivoEsperado = 0; DiscrepanciasAcumulados = @(); FuentesInvalidas = @(); PuedeCerrar = $false })
                continue
            }

            if ($method -eq 'GET' -and $path -match '^/api/Turnos/(\d+)/saldo$') {
                $id = [int]$Matches[1]
                Write-Event 'synthetic-balance-read' $path
                Write-Json $context 200 ([ordered]@{ IdTurno = $id; IdCajaOrigen = 1; SaldoPendiente = (Find-Vehicle $id).Valor; Finalizado = $false; Pagado = $false })
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Servicios/ServiciosPorTurno') {
                $id = [int]$query['idTurno']
                Write-Event 'fixture-read' $path
                Write-Json $context 200 ([object[]]@(Get-TurnServices $id))
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/TurnoServicios/Cancelaciones') {
                $page = if ([string]::IsNullOrWhiteSpace($query['page'])) { 1 } else { [int]$query['page'] }
                $pageSize = if ([string]::IsNullOrWhiteSpace($query['pageSize'])) { 50 } else { [int]$query['pageSize'] }
                if ($page -lt 1 -or $pageSize -lt 1 -or $pageSize -gt 100) {
                    Write-Json $context 400 ([ordered]@{ code = 'INVALID_PAGINATION' })
                    continue
                }
                $items = [object[]]@($turnCancellationHistory |
                    Sort-Object -Property { $_.fechaHoraCancelacionUtc } -Descending |
                    Select-Object -Skip (($page - 1) * $pageSize) -First $pageSize)
                Write-Event 'synthetic-cancellation-history-read' $path
                Write-Json $context 200 ([ordered]@{
                    total = $turnCancellationHistory.Count
                    page = $page
                    pageSize = $pageSize
                    items = $items
                })
                continue
            }

            if ($method -eq 'DELETE' -and $path -match '^/api/TurnoServicios/(\d+)$') {
                $relationId = [long]$Matches[1]
                $observation = $null
                try {
                    $reader = New-Object IO.StreamReader($context.Request.InputStream, $context.Request.ContentEncoding)
                    try {
                        $body = $reader.ReadToEnd() | ConvertFrom-Json
                        $observation = [string]$body.Observacion
                    }
                    finally { $reader.Dispose() }
                }
                catch {
                    Write-Json $context 400 ([ordered]@{ code = 'OBSERVATION_REQUIRED' })
                    continue
                }
                if ([string]::IsNullOrWhiteSpace($observation)) {
                    Write-Json $context 400 ([ordered]@{ code = 'OBSERVATION_REQUIRED' })
                    continue
                }

                $owner = $null
                foreach ($candidate in $vehicles) {
                    foreach ($serviceId in @($candidate.SelectedServiceIds)) {
                        if ([long]([int]$candidate.IdTurno * 100000 + [int]$serviceId) -eq $relationId) {
                            $owner = $candidate
                            break
                        }
                    }
                    if ($null -ne $owner) { break }
                }
                if ($null -eq $owner) {
                    Write-Json $context 404 ([ordered]@{ code = 'NOT_FOUND' })
                    continue
                }
                if ($cancelledTurnIds -contains [int]$owner.IdTurno) {
                    Write-Json $context 409 ([ordered]@{ code = 'TURN_ALREADY_CANCELLED' })
                    continue
                }
                if ($owner.Estado -and -not $owner.Pagado) {
                    Write-Json $context 409 ([ordered]@{ code = 'DEPENDENCY_LOCKED' })
                    continue
                }

                $activeServices = @(Get-TurnServices ([int]$owner.IdTurno))
                if ($activeServices.Count -eq 0) {
                    Write-Json $context 409 ([ordered]@{ code = 'TURN_NOT_ACTIVE' })
                    continue
                }

                $received = [decimal]0
                if ($null -ne $owner.MontoPagado) { $received = [decimal]$owner.MontoPagado }
                $waived = [Math]::Max([decimal]0, [decimal]$owner.Valor - $received)
                $serviceSnapshot = @($activeServices | ForEach-Object {
                    [ordered]@{
                        idTurnoServicio = $_.idTurnoServicio
                        idServicio = $_.idServicio
                        nombreServicio = $_.Nombre
                    }
                })
                [void]$cancelledTurnIds.Add([int]$owner.IdTurno)
                [void]$turnCancellationHistory.Add([ordered]@{
                    id = $nextCancellationId
                    idTurno = [int]$owner.IdTurno
                    numeroTurno = $owner.NumeroTurno
                    observacion = $observation.Trim()
                    servicios = $serviceSnapshot
                    saldoPendienteAnulado = $waived
                    fechaHoraCancelacionUtc = [DateTimeOffset]::UtcNow
                })
                $nextCancellationId++
                Write-Event 'synthetic-turn-cancelled-no-cash-write' (
                    "turn=$($owner.IdTurno);services=$($activeServices.Count);waivedBalance=$waived;observationLength=$($observation.Trim().Length)")
                Write-Json $context 204 $null
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Turnos/VehiculoEnProceso') {
                $id = [int]$query['idTurno']
                $item = Find-Vehicle $id
                Write-Event 'fixture-read' $path
                if ($null -eq $item) { Write-Json $context 404 ([ordered]@{ error = 'Synthetic turn not found.' }) }
                else { Write-Json $context 200 $item }
                continue
            }

            if ($method -eq 'GET' -and $Scenario -eq 'ActionLoadFailure' -and
                ($path -ieq '/api/Turnos/GetById' -or $path -match '^/api/Turnos/GetById/\d+$')) {
                Write-Event 'synthetic-action-load-failure' $path
                Write-Json $context 503 ([ordered]@{ error = 'Synthetic action load failure.' })
                continue
            }

            if ($method -eq 'GET' -and $path -ieq '/api/Turnos/GetById') {
                $id = [int]$query['id']
                $item = Get-Turn $id
                Write-Event 'fixture-read' $path
                if ($null -eq $item) { Write-Json $context 404 ([ordered]@{ error = 'Synthetic turn not found.' }) }
                else { Write-Json $context 200 $item }
                continue
            }

            if ($method -eq 'GET' -and $path -match '^/api/RetiroVehiculos/(\d+)$') {
                $id = [int]$Matches[1]
                $receipt = Get-Receipt $id
                Write-Event 'fixture-receipt-read' $path
                if ($null -eq $receipt) { Write-Json $context 404 ([ordered]@{ error = 'Synthetic turn not found.' }) }
                else { Write-Json $context 200 $receipt }
                continue
            }

            if ($method -eq 'POST' -and $path -match '^/api/RetiroVehiculos/(\d+)/impresiones/ingreso$') {
                $id = [int]$Matches[1]
                if ($Scenario -eq 'PrintFailure') {
                    Write-Event 'synthetic-print-failure' "turn=$id"
                    Write-Json $context 503 ([ordered]@{ error = 'Synthetic print failure; no printer was invoked.' })
                    continue
                }
                try {
                    $pdf = Send-TestPdf $id
                    Write-Event 'synthetic-pdf-printed' "turn=$id"
                    $now = [DateTimeOffset]::Now
                    Write-Json $context 200 ([ordered]@{ SolicitudId = [Guid]::NewGuid(); IdTurno = $id; AnchoMm = 80; Impresora = 'Microsoft Print to PDF'; Estado = 'SUBMITTED'; CreadoEn = $now; ActualizadoEn = $now; ErrorCodigo = $null })
                }
                catch {
                    Write-Event 'test-printer-error' ("turn=$id;error=" + $_.Exception.GetType().Name + ':' + $_.Exception.Message)
                    Write-Json $context 503 ([ordered]@{ error = 'Test printer unavailable; no physical printer fallback.' })
                }
                continue
            }

            if ($method -eq 'PUT' -and $path -match '^/api/Turnos/(\d+)/EnProceso$') {
                Write-Json $context 409 ([ordered]@{ code = 'CLIENT_UPDATE_REQUIRED' })
                continue
            }

            if ($method -eq 'GET' -and $path -match '^/api/CajaDiaria/operaciones/([^/]+)$') {
                $operation = $entryOperations[$Matches[1]]
                if ($null -eq $operation) { Write-Json $context 404 ([ordered]@{ code = 'OPERATION_UNKNOWN' }) }
                else { Write-Json $context 200 $operation.Result }
                continue
            }

            if ($method -eq 'POST' -and $path -match '^/api/Turnos/(\d+)/entrada$') {
                $id = [int]$Matches[1]
                $item = Find-Vehicle $id
                if ($null -eq $item) { Write-Json $context 404 ([ordered]@{ error = 'Synthetic turn not found.' }); continue }
                $payload = [IO.StreamReader]::new($context.Request.InputStream).ReadToEnd()
                $body = $payload | ConvertFrom-Json
                $key = [string]$body.IdOperacion
                if ($entryOperations.ContainsKey($key)) {
                    if ($entryOperations[$key].Payload -ne $payload -or $entryOperations[$key].Turn -ne $id) {
                        Write-Json $context 409 ([ordered]@{ code = 'IDEMPOTENCY_CONFLICT' })
                    }
                    else { Write-Json $context 200 $entryOperations[$key].Result }
                    continue
                }
                if (-not $body.Confirmar -or $body.IdCaja -ne 1 -or [string]::IsNullOrWhiteSpace($key)) {
                    Write-Json $context 400 ([ordered]@{ code = 'INVALID_COMMAND' }); continue
                }
                if ($body.RevisionEsperada -ne $cashRevision) {
                    Write-Json $context 409 ([ordered]@{ code = 'STALE_SUMMARY' }); continue
                }
                if ($cancelledTurnIds -contains $id) {
                    Write-Json $context 409 ([ordered]@{ code = 'TURN_ALREADY_CANCELLED' }); continue
                }
                foreach ($name in @('NombreCliente', 'NumeroCelular', 'CorreoElectronico', 'Marca', 'Observaciones', 'IdTipoVehiculo', 'Valor', 'ValorBaseComision')) {
                    $source = $name.Substring(0, 1).ToLowerInvariant() + $name.Substring(1)
                    if ($body.PSObject.Properties.Name -contains $source) {
                        $target = if ($name -eq 'NombreCliente') { 'NombreCliente' } elseif ($name -eq 'NumeroCelular') { 'NumeroCelular' } elseif ($name -eq 'CorreoElectronico') { 'CorreoElectronico' } else { $name }
                        $item.$target = if ($name -eq 'Valor' -or $name -eq 'ValorBaseComision') {
                            [decimal]::Parse([string]$body.$source, [Globalization.CultureInfo]::InvariantCulture)
                        } else { $body.$source }
                    }
                }
                if ($body.idServicios) { $item.SelectedServiceIds = @($body.idServicios) }
                $cashRevision++
                $result = [ordered]@{ IdOperacion = $body.IdOperacion; HttpStatus = 200; Resultado = [ordered]@{ idTurno = $id; idCaja = 1 }; Revisiones = [ordered]@{ '1' = $cashRevision }; ConfirmadaEnUtc = [DateTimeOffset]::Now }
                $entryOperations[$key] = @{ Payload = $payload; Turn = $id; Result = $result }
                Write-Event 'synthetic-entry-updated-in-memory' "turn=$id"
                Write-Json $context 200 $result
                continue
            }

            if ($method -eq 'POST' -and $path -match '^/api/Turnos/(\d+)/operario$') {
                $id = [int]$Matches[1]
                $item = Find-Vehicle $id
                if ($null -eq $item) { Write-Json $context 404 ([ordered]@{ code = 'NOT_FOUND' }); continue }
                $body = [IO.StreamReader]::new($context.Request.InputStream).ReadToEnd() | ConvertFrom-Json
                $operator = $operators | Where-Object { [int]$_.idOperario -eq [int]$body.IdOperario } | Select-Object -First 1
                if ($null -eq $operator) { Write-Json $context 400 ([ordered]@{ code = 'INVALID_COMMAND' }); continue }
                $item.idOperario = [int]$operator.idOperario
                $item.OperadorAsignado = $operator.NombreCompleto
                $item.OperadorOcupado = $true
                $result = [ordered]@{ idTurno = $id }
                $cashRevision++
                $revisions = [ordered]@{ '1' = $cashRevision }
                Write-Event 'synthetic-operator-assigned-in-memory' "turn=$id"
                Write-Json $context 200 ([ordered]@{ IdOperacion = $body.IdOperacion; HttpStatus = 200; Resultado = $result; Revisiones = $revisions; ConfirmadaEnUtc = [DateTimeOffset]::Now })
                continue
            }

            if ($method -eq 'POST' -and $path -match '^/api/Turnos/\d+/cobros$') {
                Write-Event 'blocked-payment-write' $path
                Write-Json $context 403 ([ordered]@{ code = 'TEST_PAYMENT_BLOCKED' })
                continue
            }

            if ($method -eq 'GET') {
                Write-Event 'unsupported-read-empty' $path
                Write-Json $context 200 @()
                continue
            }

            Write-Event 'blocked-write' ("{0} {1}" -f $method, $path)
            Write-Json $context 403 ([ordered]@{ error = 'Write operation is not enabled in the local mock.' })
        }
        catch {
            Write-Event 'mock-handler-error' ("{0} {1};error={2}:{3}" -f $method, $path, $_.Exception.GetType().Name, $_.Exception.Message)
            try { Write-Json $context 500 ([ordered]@{ error = 'Local mock handler failed.' }) } catch { }
        }
    }
}
finally {
    Write-Event 'stopped' 'loopback-only'
    $listener.Stop()
    $listener.Close()
}




