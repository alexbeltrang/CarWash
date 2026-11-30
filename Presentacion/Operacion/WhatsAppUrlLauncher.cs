using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security;

namespace CarWash.Presentacion.Operacion
{
    internal sealed class WhatsAppUrlLauncher
    {
        internal const string SuccessMessage =
            "WhatsApp se abrió para revisión manual. El envío no está confirmado.";
        internal const string FailureMessage =
            "No se pudo abrir WhatsApp. El mensaje no se envió.";

        private readonly Action<string> openUrl;

        internal WhatsAppUrlLauncher(Action<string>? openUrl = null)
        {
            this.openUrl = openUrl ?? OpenExternally;
        }

        internal bool TryOpen(string url, out string status)
        {
            try
            {
                openUrl(url);
                status = SuccessMessage;
                return true;
            }
            catch (Win32Exception)
            {
                status = FailureMessage;
                return false;
            }
            catch (InvalidOperationException)
            {
                status = FailureMessage;
                return false;
            }
            catch (SecurityException)
            {
                status = FailureMessage;
                return false;
            }
        }

        private static void OpenExternally(string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
