using System.ComponentModel;
using CarWash.Presentacion.Operacion;
using CarWash.Presentacion.Principal;

var actionCases = new[]
{
    (DashboardActionRouting.ExitKey, DashboardVehicleAction.Exit),
    (DashboardActionRouting.UpdateEntryKey, DashboardVehicleAction.UpdateEntry),
    (DashboardActionRouting.ChangeOperatorKey, DashboardVehicleAction.ChangeOperator),
    (DashboardActionRouting.PrintTicketKey, DashboardVehicleAction.PrintTicket),
    (DashboardActionRouting.IncomingMessageKey, DashboardVehicleAction.IncomingMessage),
    (DashboardActionRouting.ReadyMessageKey, DashboardVehicleAction.ReadyMessage),
    (DashboardActionRouting.EndOfDayReminderKey, DashboardVehicleAction.EndOfDayReminder),
    (DashboardActionRouting.CancelServiceKey, DashboardVehicleAction.CancelService)
};

var checks = 0;
var renderedTemplate = WhatsAppManualTemplateRenderer.Render(
    "Hola {NombreCliente}. Placa {Placa}. Servicios: {Servicios}. Total: {Total}.",
    new Dictionary<string, string?>
    {
        ["NombreCliente"] = "ANA",
        ["Placa"] = "ABC123",
        ["Servicios"] = "Lavado: $30.000",
        ["Total"] = "$30.000"
    });
Check(renderedTemplate == "Hola ANA. Placa ABC123. Servicios: Lavado: $30.000. Total: $30.000.",
    "Manual template rendering substitutes the confirmed message values.");
var unresolvedTemplateRejected = false;
try
{
    WhatsAppManualTemplateRenderer.Render(
        "Placa {Placa}; dato {DatoNoDisponible}",
        new Dictionary<string, string?> { ["Placa"] = "ABC123" });
}
catch (InvalidOperationException)
{
    unresolvedTemplateRejected = true;
}
Check(unresolvedTemplateRejected,
    "Manual template rendering rejects missing values instead of leaving markers in the draft.");
var emptyTemplateValueRejected = false;
try
{
    WhatsAppManualTemplateRenderer.Render(
        "Placa {Placa}",
        new Dictionary<string, string?> { ["Placa"] = " " });
}
catch (InvalidOperationException)
{
    emptyTemplateValueRejected = true;
}
Check(emptyTemplateValueRejected, "Manual template rendering rejects empty marker values.");
checks += 3;

var failingLauncher = new WhatsAppUrlLauncher(_ => throw new Win32Exception("test-only failure"));
var launchFailed = failingLauncher.TryOpen(
    "https://wa.me/12025550104?text=synthetic",
    out var failureMessage);
Check(!launchFailed, "A failed external launch is reported as a failure.");
Check(failureMessage == WhatsAppUrlLauncher.FailureMessage,
    "A failed external launch produces the explicit no-send message.");
checks += 2;

string? openedUrl = null;
var testLauncher = new WhatsAppUrlLauncher(url => openedUrl = url);
var launchSucceeded = testLauncher.TryOpen(
    "https://wa.me/12025550104?text=synthetic",
    out var successMessage);
Check(launchSucceeded && openedUrl == "https://wa.me/12025550104?text=synthetic",
    "An injected launcher receives the URL without opening an external application.");
Check(successMessage == WhatsAppUrlLauncher.SuccessMessage,
    "A successful handoff states that message delivery is unconfirmed.");
checks += 2;

var turns = new[]
{
    new SelectedTurn(104, "ABC123"),
    new SelectedTurn(205, "ABC123")
};

Check(DashboardActionRouting.FromDialogResult(true) == DashboardActionOutcome.Accepted,
    "An accepted dialog maps to Accepted.");
Check(DashboardActionRouting.FromDialogResult(false) == DashboardActionOutcome.Cancelled,
    "A cancelled dialog maps to Cancelled.");
Check(!DashboardActionRouting.CanExitVehicle(null) &&
      !DashboardActionRouting.CanExitVehicle(0) &&
      DashboardActionRouting.CanExitVehicle(1),
    "Vehicle exit requires a valid assigned operator.");
Check(DashboardActionRouting.IsTurnPending(104, 104, null) &&
      !DashboardActionRouting.IsTurnPending(104, 104, DateTimeOffset.UtcNow) &&
      !DashboardActionRouting.IsTurnPending(104, 205, null),
    "Manual reminders require the selected turn to remain pending in the latest receipt.");
checks += 4;

foreach (var (key, expectedAction) in actionCases)
{
    foreach (var turn in turns)
    {
        foreach (var scenario in new[]
        {
            (Name: "accepted", Outcome: DashboardActionRouting.FromDialogResult(true), Throws: false),
            (Name: "cancelled", Outcome: DashboardActionRouting.FromDialogResult(false), Throws: false),
            (Name: "error", Outcome: DashboardActionOutcome.Failed, Throws: true)
        })
        {
            var callCounts = Enum.GetValues<DashboardVehicleAction>()
                .ToDictionary(action => action, _ => 0);

            Func<SelectedTurn, int, Task<DashboardActionOutcome>> HandlerFor(DashboardVehicleAction action) =>
                (selected, turnId) =>
                {
                    callCounts[action]++;
                    Check(ReferenceEquals(turn, selected), $"'{key}' {scenario.Name} preserves selected turn instance.");
                    Check(turn.IdTurno == turnId, $"'{key}' {scenario.Name} passes selected IdTurno {turn.IdTurno}.");
                    checks += 2;
                    if (scenario.Throws)
                        throw new InvalidOperationException("test-only failure");
                    return Task.FromResult(scenario.Outcome);
                };

            var handlers = new DashboardActionHandlers<SelectedTurn>(
                HandlerFor(DashboardVehicleAction.Exit),
                HandlerFor(DashboardVehicleAction.UpdateEntry),
                HandlerFor(DashboardVehicleAction.ChangeOperator),
                HandlerFor(DashboardVehicleAction.PrintTicket),
                HandlerFor(DashboardVehicleAction.IncomingMessage),
                HandlerFor(DashboardVehicleAction.ReadyMessage),
                HandlerFor(DashboardVehicleAction.EndOfDayReminder),
                HandlerFor(DashboardVehicleAction.CancelService));

            var result = await DashboardActionRouting.DispatchAsync(
                turn, turn.IdTurno, key, handlers);

            Check(callCounts[expectedAction] == 1, $"'{key}' dispatches to its {expectedAction} production slot.");
            Check(callCounts.Where(entry => entry.Key != expectedAction).All(entry => entry.Value == 0),
                $"'{key}' does not dispatch to another action slot.");
            Check(result.Outcome == scenario.Outcome, $"'{key}' preserves the {scenario.Name} outcome.");
            Check((result.Error != null) == scenario.Throws, $"'{key}' maps thrown errors to a failed result.");

            var shouldRefresh = scenario.Outcome == DashboardActionOutcome.Accepted &&
                (expectedAction == DashboardVehicleAction.Exit ||
                 expectedAction == DashboardVehicleAction.UpdateEntry ||
                expectedAction == DashboardVehicleAction.ChangeOperator ||
                expectedAction == DashboardVehicleAction.CancelService);
            Check(DashboardActionRouting.ShouldRefreshDashboard(expectedAction, result) == shouldRefresh,
                $"'{key}' refresh behavior matches its {scenario.Name} outcome.");
            checks += 6;
        }
    }
}

var invalidHandlers = new DashboardActionHandlers<SelectedTurn>(
    NeverCalled, NeverCalled, NeverCalled, NeverCalled, NeverCalled, NeverCalled, NeverCalled, NeverCalled);
var invalidResult = await DashboardActionRouting.DispatchAsync(
    turns[0], turns[0].IdTurno, "unknown", invalidHandlers);
Check(invalidResult.Outcome == DashboardActionOutcome.Failed && invalidResult.Error == null,
    "Unknown keys fail closed without invoking an action.");
Check(!DashboardActionRouting.ShouldRefreshDashboard(DashboardVehicleAction.Exit, invalidResult),
    "Unknown keys never refresh dashboard data.");
checks += 2;

Console.WriteLine($"Passed {checks} production dispatch seam checks.");

static Task<DashboardActionOutcome> NeverCalled(SelectedTurn selected, int turnId) =>
    throw new InvalidOperationException("An unknown action must not invoke a handler.");

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed record SelectedTurn(int IdTurno, string Placa);
