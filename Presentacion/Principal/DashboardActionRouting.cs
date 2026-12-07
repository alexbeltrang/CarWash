using System;
using System.Threading.Tasks;

namespace CarWash.Presentacion.Principal
{
    internal enum DashboardVehicleAction
    {
        Exit,
        UpdateEntry,
        ChangeOperator,
        PrintTicket,
        IncomingMessage,
        ReadyMessage,
        EndOfDayReminder,
        CancelService
    }

    internal enum DashboardActionOutcome
    {
        Cancelled,
        Accepted,
        NotApplicable,
        Failed
    }

    internal sealed class DashboardActionDispatchResult
    {
        internal DashboardActionOutcome Outcome { get; }
        internal Exception? Error { get; }

        internal DashboardActionDispatchResult(DashboardActionOutcome outcome, Exception? error = null)
        {
            Outcome = outcome;
            Error = error;
        }
    }

    internal sealed class DashboardActionHandlers<TSelection> where TSelection : class
    {
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> exit;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> updateEntry;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> changeOperator;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> printTicket;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> incomingMessage;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> readyMessage;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> endOfDayReminder;
        private readonly Func<TSelection, int, Task<DashboardActionOutcome>> cancelService;

        internal DashboardActionHandlers(
            Func<TSelection, int, Task<DashboardActionOutcome>> exit,
            Func<TSelection, int, Task<DashboardActionOutcome>> updateEntry,
            Func<TSelection, int, Task<DashboardActionOutcome>> changeOperator,
            Func<TSelection, int, Task<DashboardActionOutcome>> printTicket,
            Func<TSelection, int, Task<DashboardActionOutcome>> incomingMessage,
            Func<TSelection, int, Task<DashboardActionOutcome>> readyMessage,
            Func<TSelection, int, Task<DashboardActionOutcome>> endOfDayReminder,
            Func<TSelection, int, Task<DashboardActionOutcome>> cancelService)
        {
            this.exit = exit ?? throw new ArgumentNullException(nameof(exit));
            this.updateEntry = updateEntry ?? throw new ArgumentNullException(nameof(updateEntry));
            this.changeOperator = changeOperator ?? throw new ArgumentNullException(nameof(changeOperator));
            this.printTicket = printTicket ?? throw new ArgumentNullException(nameof(printTicket));
            this.incomingMessage = incomingMessage ?? throw new ArgumentNullException(nameof(incomingMessage));
            this.readyMessage = readyMessage ?? throw new ArgumentNullException(nameof(readyMessage));
            this.endOfDayReminder = endOfDayReminder ?? throw new ArgumentNullException(nameof(endOfDayReminder));
            this.cancelService = cancelService ?? throw new ArgumentNullException(nameof(cancelService));
        }

        internal Task<DashboardActionOutcome> Execute(
            DashboardVehicleAction action,
            TSelection selection,
            int turnId)
        {
            switch (action)
            {
                case DashboardVehicleAction.Exit:
                    return exit(selection, turnId);
                case DashboardVehicleAction.UpdateEntry:
                    return updateEntry(selection, turnId);
                case DashboardVehicleAction.ChangeOperator:
                    return changeOperator(selection, turnId);
                case DashboardVehicleAction.PrintTicket:
                    return printTicket(selection, turnId);
                case DashboardVehicleAction.IncomingMessage:
                    return incomingMessage(selection, turnId);
                case DashboardVehicleAction.ReadyMessage:
                    return readyMessage(selection, turnId);
                case DashboardVehicleAction.EndOfDayReminder:
                    return endOfDayReminder(selection, turnId);
                case DashboardVehicleAction.CancelService:
                    return cancelService(selection, turnId);
                default:
                    return Task.FromResult(DashboardActionOutcome.Failed);
            }
        }
    }

    internal static class DashboardActionRouting
    {
        internal const string ExitKey = "salida";
        internal const string UpdateEntryKey = "actualizar";
        internal const string ChangeOperatorKey = "operario";
        internal const string PrintTicketKey = "imprimir";
        internal const string IncomingMessageKey = "mensaje-ingreso";
        internal const string ReadyMessageKey = "mensaje-salida";
        internal const string EndOfDayReminderKey = "recordatorio-fin-jornada";
        internal const string CancelServiceKey = "cancelar-servicio";

        internal static bool CanExitVehicle(int? assignedOperatorId) =>
            assignedOperatorId.GetValueOrDefault() > 0;

        internal static bool IsTurnPending(
            int selectedTurnId,
            int currentTurnId,
            DateTimeOffset? deliveredAt) =>
            selectedTurnId > 0 && selectedTurnId == currentTurnId && !deliveredAt.HasValue;

        internal static bool TryParse(string key, out DashboardVehicleAction action)
        {
            switch (key)
            {
                case ExitKey:
                    action = DashboardVehicleAction.Exit;
                    return true;
                case UpdateEntryKey:
                    action = DashboardVehicleAction.UpdateEntry;
                    return true;
                case ChangeOperatorKey:
                    action = DashboardVehicleAction.ChangeOperator;
                    return true;
                case PrintTicketKey:
                    action = DashboardVehicleAction.PrintTicket;
                    return true;
                case IncomingMessageKey:
                    action = DashboardVehicleAction.IncomingMessage;
                    return true;
                case ReadyMessageKey:
                    action = DashboardVehicleAction.ReadyMessage;
                    return true;
                case EndOfDayReminderKey:
                    action = DashboardVehicleAction.EndOfDayReminder;
                    return true;
                case CancelServiceKey:
                    action = DashboardVehicleAction.CancelService;
                    return true;
                default:
                    action = default(DashboardVehicleAction);
                    return false;
            }
        }

        internal static async Task<DashboardActionDispatchResult> DispatchAsync<TSelection>(
            TSelection selection,
            int turnId,
            string key,
            DashboardActionHandlers<TSelection> handlers)
            where TSelection : class
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            if (handlers == null) throw new ArgumentNullException(nameof(handlers));
            if (!TryParse(key, out var action))
                return new DashboardActionDispatchResult(DashboardActionOutcome.Failed);

            try
            {
                var outcome = await handlers.Execute(action, selection, turnId);
                return new DashboardActionDispatchResult(outcome);
            }
            catch (Exception error)
            {
                return new DashboardActionDispatchResult(DashboardActionOutcome.Failed, error);
            }
        }

        internal static DashboardActionOutcome FromDialogResult(bool accepted)
        {
            return accepted ? DashboardActionOutcome.Accepted : DashboardActionOutcome.Cancelled;
        }

        internal static bool ShouldRefreshDashboard(
            DashboardVehicleAction action,
            DashboardActionDispatchResult result)
        {
            return result != null &&
                result.Outcome == DashboardActionOutcome.Accepted &&
                (action == DashboardVehicleAction.Exit ||
                 action == DashboardVehicleAction.UpdateEntry ||
                 action == DashboardVehicleAction.ChangeOperator ||
                 action == DashboardVehicleAction.CancelService);
        }
    }
}
