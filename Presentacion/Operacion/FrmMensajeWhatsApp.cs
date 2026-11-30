using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    public partial class FrmMensajeWhatsApp : CarWash.Presentacion.FormularioConTema
    {
        private readonly WhatsAppUrlLauncher urlLauncher;

        public FrmMensajeWhatsApp(string? telefono, string? mensaje)
            : this(telefono, mensaje, new WhatsAppUrlLauncher())
        {
        }

        internal FrmMensajeWhatsApp(
            string? telefono,
            string? mensaje,
            WhatsAppUrlLauncher urlLauncher)
        {
            this.urlLauncher = urlLauncher ?? throw new ArgumentNullException(nameof(urlLauncher));
            InitializeComponent();
            txtTelefono.Text = telefono ?? "";
            txtMensaje.Text = mensaje ?? "";
            txtTelefono.TextChanged += (_, __) => ActualizarControles();
            txtPrefijo.TextChanged += (_, __) => ActualizarControles();
            txtMensaje.TextChanged += (_, __) => ActualizarControles();
            ActualizarControles();
        }

        private void ActualizarControles()
        {
            var phone = NormalizarTelefono(txtTelefono.Text, txtPrefijo.Text);
            btnAbrir.Enabled = phone != null && !string.IsNullOrWhiteSpace(txtMensaje.Text);
            lblEstado.Text = phone == null
                ? (string.IsNullOrWhiteSpace(txtTelefono.Text)
                    ? "El ingreso no tiene un teléfono utilizable."
                    : "Revise el teléfono y el prefijo de país.")
                : "Revise el borrador. Abrir WhatsApp no envía ni confirma la entrega.";
        }

        private static string? NormalizarTelefono(string? telefono, string? prefijo)
        {
            var value = Regex.Replace((telefono ?? "").Trim(), @"[\s().-]", "");
            if (!value.StartsWith("+", StringComparison.Ordinal))
            {
                var country = (prefijo ?? "").Trim();
                if (!Regex.IsMatch(country, @"^\+[1-9][0-9]{0,2}$") ||
                    !Regex.IsMatch(value, @"^[0-9]+$")) return null;
                value = country + value;
            }
            if (!Regex.IsMatch(value, @"^\+[1-9][0-9]{7,14}$")) return null;
            return value.Substring(1);
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            var telefono = NormalizarTelefono(txtTelefono.Text, txtPrefijo.Text);
            if (telefono == null)
            {
                lblEstado.Text = "Revise el teléfono y el prefijo de país.";
                return;
            }

            var url = "https://wa.me/" + telefono + "?text=" + Uri.EscapeDataString(txtMensaje.Text);
            if (!urlLauncher.TryOpen(url, out var status))
            {
                lblEstado.Text = status;
                return;
            }

            lblEstado.Text = status;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
