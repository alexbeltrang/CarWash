# Dashboard UI acceptance: local mock only

This harness runs a **copy** of `bin\Debug\CarWash.exe`, redirects its copied
configuration to a loopback-only fake API, and points `NameLDB` at a new
per-run SQLite file under `%LOCALAPPDATA%\CarWash\DashboardAcceptance`. It does
not change `CarWash.exe.config`, the production project, production services,
or the shared `%ProgramData%\SplashCar\CarWash.db`. The fake API listens only on
`127.0.0.1`; supported edits/operator assignments affect in-memory synthetic
fixtures, payment writes are rejected, and unknown writes are rejected.

## Setup

1. In `D:\WorkGitHub\CarWash`, build the desktop app in the x64 Debug
   configuration. From PowerShell, resolve and run MSBuild:

   ```powershell
   $msbuild = Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio" -Filter MSBuild.exe -Recurse |
     Where-Object { $_.FullName -match '\\MSBuild\\Current\\Bin\\MSBuild\.exe$' } |
     Select-Object -First 1 -ExpandProperty FullName
   & $msbuild .\CarWash.csproj /t:Build /p:Configuration=Debug /p:Platform=x64 /verbosity:quiet /nologo
   ```

   The harness requires the resulting `bin\Debug\CarWash.exe` and
   `CarWash.exe.config`.
2. Start the isolated app and mock API:

   ```powershell
   Set-Location 'D:\WorkGitHub\CarWash'
   .\TestSupport\DashboardAcceptance\Start-LocalMockAcceptance.ps1
   ```

3. Sign in with any non-empty username and password. They are accepted only by
   the local mock and are not stored or logged. Close the app to stop the mock.
   Use the printed per-run directory to inspect `mock-api-events.log` and
   `prints\`.

To exercise isolated failure states, close the current app/mock and start a
separate run with exactly one scenario:

```powershell
.\TestSupport\DashboardAcceptance\Start-LocalMockAcceptance.ps1 -Scenario EmptyVehicleList
.\TestSupport\DashboardAcceptance\Start-LocalMockAcceptance.ps1 -Scenario ActionLoadFailure
.\TestSupport\DashboardAcceptance\Start-LocalMockAcceptance.ps1 -Scenario PrintFailure
```

- `EmptyVehicleList` returns an empty list for the dashboard's active-vehicle
  query; no fixture vehicle is shown.
- `ActionLoadFailure` leaves the dashboard list available but returns HTTP 503
  for the selected-turn edit lookup. Open **Actualizar entrada** and confirm
  the error is visible and saving is unavailable; cancel the dialog.
- `PrintFailure` returns HTTP 503 before calling the virtual printer. Open
  **Imprimir ticket** and confirm the failure is reported; no PDF or paper is
  produced by this scenario.

The scenario name is validated by the launcher. Each run still uses a copied
application, an isolated SQLite file, and the loopback-only mock; `Normal`
remains the default.

A different local port can be passed if `53197` is occupied:

```powershell
.\TestSupport\DashboardAcceptance\Start-LocalMockAcceptance.ps1 -Port 53198
```

The script fails instead of contacting a non-loopback server if the local
listener does not start or does not provide the current turn-service/history
contract. If an old harness is still running, close it or choose a free port
with `-Port 53198`. If startup reports a missing/failed test printer, stop; do
not use a physical printer as a fallback.

## Synthetic data and scenarios

`fixtures.json` contains four fake turns, two with the same `MOCK123` plate but
different turn IDs (`104`, `205`), customers, services, and operator assignment.
Turn `309` has no phone; turn `412` supplies a fourth card for grid-layout
acceptance. The operators, service names, email addresses, and
phone values are synthetic; `example.invalid` and the reserved
`202-555-01xx` numbers are not customer contacts.

Use the dashboard acceptance scenarios against these records:

- Start a fresh `Normal` run and check the dashboard before cancelling turn
  104. At a desktop width that provides about 1,200 px or more to the card
  panel, verify four vertical cards fit in a row. Restore and narrow the window;
  verify the column count decreases while card data and all seven stacked actions
  remain visible, using scrolling rather than clipping.
- Compare both `MOCK123` cards and exercise actions on IDs 104 and 205 to check
  selected-turn identity.
- Open **Salida vehículo** and cancel; do not confirm a payment. Any attempted
  payment write is blocked locally and appears as `blocked-payment-write`.
- Edit turn 104, save, confirm the matching card changes; edit again and cancel.
  The fake API keeps accepted edits in memory for that run only.
- Confirm **Salida vehículo** is disabled on turn 205 until an operator is
  assigned; assigning an operator and refreshing the card enables it.
- On turn 104, open **Cancelar turno**, review the full service list and confirm.
  Enter a nonblank observation/justification before confirming. Verify the
  card disappears and the history increases by one turn, with its service
  snapshot, observation, and waived balance. The mock logs
  `synthetic-turn-cancelled-no-cash-write` and never writes cash movements.
  Repeating cancellation for the same turn must return a conflict.
- Assign/reassign one of the synthetic operators and confirm only the chosen
  turn changes; this mutation is in memory only.
- Use **Imprimir ticket** on turn 104 or 205. The local mock prints a clearly
  marked synthetic ticket to **Microsoft Print to PDF** and writes the PDF under
  the per-run `prints\` folder. This is a local virtual-printer output, not a
  server print job and never physical paper.
- Open each WhatsApp draft, inspect the synthetic phone and message, then cancel.
  Do not press **Abrir WhatsApp** or activate any generated link.
- Check turn 309’s missing-phone state. Inspect the event log to ensure all
  service requests were to the local mock and no payment or cash-write event
  occurred during cancellation.

The harness does not certify external WhatsApp delivery, production API behavior,
or a real printer. `MockApi.ps1` responds with fixture data; it does not forward
requests to another host. Its request log records route and outcome only, not
request bodies or message text.

## WhatsApp link validation without opening a contact

Review/cancel the dialog in the isolated app. Separately validate the *expected
URL syntax and encoding offline* with this PowerShell snippet; it only creates
and prints a string and must not be passed to `Start-Process`, a browser, or
WhatsApp:

```powershell
$phone = '12025550104'
$message = 'Synthetic local test; never send'
$link = 'https://wa.me/{0}?text={1}' -f $phone, [Uri]::EscapeDataString($message)
$uri = [Uri]$link
if ($uri.Scheme -ne 'https' -or $uri.Host -ne 'wa.me' -or $uri.AbsolutePath -ne "/$phone") {
    throw 'Unexpected offline WhatsApp URL shape.'
}
$link
[Uri]::UnescapeDataString(($uri.Query -replace '^\?text=', ''))
```

This checks only the expected `wa.me` URL shape and percent encoding for a
reserved synthetic number. It intentionally does not open the link, contact a
WhatsApp handler, or establish that a message was delivered. Do not use any
real phone number during this procedure.

## Scope and evidence

The harness provides a non-production environment for manual UI acceptance; it
does not automate or itself assert the WinForms interaction. Record each UI
scenario as passed only after actually performing it in the launched isolated
copy. The existing `CarWash.ActionRouting.Tests` runner remains the automated
production dispatch-seam test and is separate from this UI harness.

## New-entry save regression

`TestSupport\Ingreso.Tests` tests the actual desktop assembly against a temporary
loopback listener, without printing, sending email, or writing production data.
After building the desktop Debug assembly, build and execute this runner:

```powershell
& $msbuild .\TestSupport\Ingreso.Tests\Ingreso.Tests.csproj /restore /t:Build /verbosity:quiet /nologo
.\TestSupport\Ingreso.Tests\bin\Debug\net481\Ingreso.Tests.exe
```

It verifies that the queried cash box is assigned to the entry form, its ID is
sent when registering, session credentials accompany writes, and HTTP failures,
unconfirmed IDs, and expired sessions are surfaced instead of returning zero.
It also invokes the real Save handler with synthetic fields, verifies the linked
service and successful dialog completion, and rejects duplicate clicks while the
save is pending. Its email and print requests receive fake local responses only.
New entries send only creation fields: exit dates, credit-customer IDs, operator
assignment, and payment/commission state are omitted. Sending desktop default
values for nullable exit/credit fields causes the API to reject creation with
`409 CLIENT_UPDATE_REQUIRED`. The regression runner checks this payload contract
and verifies that structured rejection codes remain available to the operator.
Saving the form now checks the active cash box at click time, reports failures
in a modal dialog, and retains the entered fields when saving fails. If the
entry was created but a service failed, the warning identifies the turn and
instructs the operator to review it rather than create another entry.
The existing dashboard mock still rejects unknown writes; it does not support
manual new-entry creation.

The same runner exercises the actual **Actualizar entrada** Save handler against
`POST /api/Turnos/{id}/entrada`, including selected-turn identity, loaded cash
revision, invariant amount strings, service IDs, successful completion, visible
stale-revision rejection without clearing fields, and recovery of an uncertain
operation by UUID lookup rather than another write. Loading also rejects an
entry whose cash revision changes while its fields/services are being read.
The dashboard mock accepts
this audited edit contract in memory; its legacy `PUT .../EnProceso` route now
returns the same `CLIENT_UPDATE_REQUIRED` rejection as production.

