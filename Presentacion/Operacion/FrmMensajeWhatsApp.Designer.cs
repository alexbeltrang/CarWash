using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    partial class FrmMensajeWhatsApp
    {
        private TextBox txtTelefono;
        private TextBox txtPrefijo;
        private TextBox txtMensaje;
        private Label lblEstado;
        private Button btnAbrir;
        private Button btnCancelar;

        private void InitializeComponent()
        {
            Text = "Preparar mensaje de WhatsApp";
            ClientSize = new Size(620, 510);
            MinimumSize = new Size(620, 510);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var title = new Label
            {
                Text = "REVISAR MENSAJE",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 75, 110),
                AutoSize = true,
                Location = new Point(22, 18)
            };
            Controls.Add(title);

            var prefixLabel = new Label
            {
                Text = "Prefijo de país:",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(22, 67)
            };
            Controls.Add(prefixLabel);

            txtPrefijo = new TextBox
            {
                Text = "+57",
                Font = new Font("Segoe UI", 10F),
                Location = new Point(22, 90),
                Size = new Size(110, 28)
            };
            Controls.Add(txtPrefijo);

            var recipientLabel = new Label
            {
                Text = "Teléfono (puede incluir código de país):",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(150, 67)
            };
            Controls.Add(recipientLabel);

            txtTelefono = new TextBox
            {
                Font = new Font("Segoe UI", 10F),
                Location = new Point(150, 90),
                Size = new Size(442, 28)
            };
            Controls.Add(txtTelefono);

            txtMensaje = new TextBox
            {
                Font = new Font("Segoe UI", 9F),
                Location = new Point(22, 132),
                Size = new Size(570, 260),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                AcceptsReturn = true
            };
            Controls.Add(txtMensaje);

            lblEstado = new Label
            {
                Location = new Point(22, 405),
                Size = new Size(570, 38),
                ForeColor = Color.FromArgb(170, 45, 45),
                Font = new Font("Segoe UI", 9F),
                AutoEllipsis = true
            };
            Controls.Add(lblEstado);

            btnAbrir = new Button
            {
                Text = "Abrir WhatsApp",
                Location = new Point(322, 455),
                Size = new Size(128, 36),
                BackColor = Color.FromArgb(37, 211, 102),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Enabled = false
            };
            btnAbrir.FlatAppearance.BorderSize = 0;
            btnAbrir.Click += btnAbrir_Click;
            Controls.Add(btnAbrir);

            btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(464, 455),
                Size = new Size(128, 36),
                BackColor = Color.FromArgb(127, 140, 141),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnCancelar.FlatAppearance.BorderSize = 0;
            btnCancelar.Click += btnCancelar_Click;
            Controls.Add(btnCancelar);
            CancelButton = btnCancelar;
        }
    }
}
