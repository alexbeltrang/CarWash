#nullable enable
using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Principal
{
    partial class VehiculoCard
    {
        private Label lblPlaca = null!;
        private Label lblCliente = null!;
        private Label lblTelefono = null!;
        private Label lblFecha = null!;
        private Label lblTicket = null!;
        private Label lblOrden = null!;
        private Label lblMarcaTipo = null!;
        private Label lblOperario = null!;
        private Label lblEmpresa = null!;
        private Label lblValor = null!;
        private FlowLayoutPanel actions = null!;

        private void InitializeComponent()
        {
            SuspendLayout();
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;
            Margin = new Padding(8);
            Size = new Size(280, 530);
            MinimumSize = new Size(280, 530);

            var details = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 10,
                Dock = DockStyle.Top,
                Height = 200,
                Padding = new Padding(12, 8, 12, 2),
                BackColor = Color.White
            };
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            for (var i = 0; i < 9; i++)
                details.RowStyles.Add(new RowStyle(SizeType.Absolute, i == 5 ? 32 : 16));

            lblPlaca = MakeLabel(new Font("Segoe UI", 13F, FontStyle.Bold), Color.FromArgb(35, 75, 110));
            lblCliente = MakeLabel(new Font("Segoe UI", 9F, FontStyle.Bold));
            lblTelefono = MakeLabel();
            lblFecha = MakeLabel();
            lblTicket = MakeLabel();
            lblOrden = MakeLabel();
            lblMarcaTipo = MakeLabel();
            lblOperario = MakeLabel();
            lblEmpresa = MakeLabel();
            lblValor = MakeLabel(new Font("Segoe UI", 9F, FontStyle.Bold));
            details.Controls.Add(lblPlaca, 0, 0);
            details.Controls.Add(lblCliente, 0, 1);
            details.Controls.Add(lblTelefono, 0, 2);
            details.Controls.Add(lblFecha, 0, 3);
            details.Controls.Add(lblTicket, 0, 4);
            details.Controls.Add(lblOrden, 0, 5);
            details.Controls.Add(lblMarcaTipo, 0, 6);
            details.Controls.Add(lblOperario, 0, 7);
            details.Controls.Add(lblEmpresa, 0, 8);
            details.Controls.Add(lblValor, 0, 9);

            actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 2, 8, 8),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.White
            };
            actions.SizeChanged += (sender, e) => AjustarAnchoBotones();
            btnSalida = AddButton("Salida vehículo", DashboardActionRouting.ExitKey, Color.FromArgb(41, 128, 185));
            AddButton("Actualizar entrada", DashboardActionRouting.UpdateEntryKey, Color.FromArgb(52, 152, 219));
            AddButton("Cambiar operario", DashboardActionRouting.ChangeOperatorKey, Color.FromArgb(39, 174, 96));
            AddButton("Imprimir ticket", DashboardActionRouting.PrintTicketKey, Color.FromArgb(127, 140, 141));
            AddButton("Mensaje de ingreso", DashboardActionRouting.IncomingMessageKey, Color.FromArgb(37, 211, 102));
            AddButton("Mensaje de salida", DashboardActionRouting.ReadyMessageKey, Color.FromArgb(22, 160, 133));
            AddButton("Recordatorio fin de jornada", DashboardActionRouting.EndOfDayReminderKey, Color.FromArgb(230, 126, 34));
            AddButton("Cancelar turno", DashboardActionRouting.CancelServiceKey, Color.FromArgb(192, 57, 43));

            Controls.Add(actions);
            Controls.Add(details);
            ResumeLayout(false);
            PerformLayout();
        }

        private static Label MakeLabel(Font? font = null, Color? color = null) =>
            new Label
            {
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Font = font ?? new Font("Segoe UI", 8.5F),
                ForeColor = color ?? Color.FromArgb(60, 60, 60),
                TextAlign = ContentAlignment.MiddleLeft
            };

        private Button AddButton(string text, string action, Color color)
        {
            var button = new Button
            {
                Text = text,
                Tag = action,
                Width = 128,
                Height = 32,
                Margin = new Padding(3),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += ActionClick;
            actions.Controls.Add(button);
            return button;
        }
    }
}
