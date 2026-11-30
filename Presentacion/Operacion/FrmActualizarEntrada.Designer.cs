using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    partial class FrmActualizarEntrada
    {
        private TextBox txtIdTurno;
        private TextBox txtPlaca;
        private TextBox txtCliente;
        private TextBox txtTelefono;
        private TextBox txtCorreo;
        private TextBox txtMarca;
        private TextBox txtObservaciones;
        private TextBox txtValor;
        private TextBox txtValorBase;
        private ComboBox cmbTipoVehiculo;
        private CheckedListBox clbServicios;
        private Label lblEstado;
        private Button btnGuardar;
        private Button btnCancelar;

        private void InitializeComponent()
        {
            Text = "Actualizar entrada";
            ClientSize = new Size(700, 610);
            MinimumSize = new Size(700, 610);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);

            var title = new Label
            {
                Text = "ACTUALIZAR ENTRADA",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 75, 110),
                AutoSize = true,
                Location = new Point(22, 18)
            };
            Controls.Add(title);

            var fields = new TableLayoutPanel
            {
                Location = new Point(22, 62),
                Size = new Size(390, 430),
                ColumnCount = 2,
                RowCount = 9,
                BackColor = Color.White,
                Padding = new Padding(12)
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var i = 0; i < 9; i++) fields.RowStyles.Add(new RowStyle(SizeType.Absolute, i >= 7 ? 78 : 38));

            txtIdTurno = MakeTextBox(true);
            txtPlaca = MakeTextBox(true);
            txtCliente = MakeTextBox(false);
            txtTelefono = MakeTextBox(false);
            txtCorreo = MakeTextBox(false);
            txtMarca = MakeTextBox(false);
            txtObservaciones = MakeTextBox(false);
            txtObservaciones.Multiline = true;
            txtValor = MakeTextBox(false);
            txtValorBase = MakeTextBox(false);
            cmbTipoVehiculo = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };
            cmbTipoVehiculo.SelectedIndexChanged += cmbTipoVehiculo_SelectedIndexChanged;

            AddField(fields, 0, "Turno:", txtIdTurno);
            AddField(fields, 1, "Placa:", txtPlaca);
            AddField(fields, 2, "Cliente:", txtCliente);
            AddField(fields, 3, "Teléfono:", txtTelefono);
            AddField(fields, 4, "Correo:", txtCorreo);
            AddField(fields, 5, "Marca:", txtMarca);
            AddField(fields, 6, "Tipo de vehículo:", cmbTipoVehiculo);
            AddField(fields, 7, "Observaciones:", txtObservaciones);
            AddField(fields, 8, "Valor / base:", MakeValuePanel());
            Controls.Add(fields);

            Controls.Add(new Label
            {
                Text = "Servicios asociados:",
                Location = new Point(428, 40),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            });
            clbServicios = new CheckedListBox
            {
                Location = new Point(428, 62),
                Size = new Size(248, 430),
                CheckOnClick = true,
                Font = new Font("Segoe UI", 9F),
                BackColor = Color.White
            };
            clbServicios.ItemCheck += clbServicios_ItemCheck;
            Controls.Add(clbServicios);

            lblEstado = new Label
            {
                Location = new Point(22, 507),
                Size = new Size(654, 30),
                ForeColor = Color.FromArgb(170, 45, 45),
                Font = new Font("Segoe UI", 9F),
                AutoEllipsis = true
            };
            Controls.Add(lblEstado);

            btnGuardar = MakeButton("Guardar cambios", Color.FromArgb(39, 174, 96));
            btnGuardar.Location = new Point(402, 550);
            btnGuardar.Click += btnGuardar_Click;
            btnCancelar = MakeButton("Cancelar", Color.FromArgb(127, 140, 141));
            btnCancelar.Location = new Point(547, 550);
            btnCancelar.Click += btnCancelar_Click;
            Controls.Add(btnGuardar);
            Controls.Add(btnCancelar);
            AcceptButton = btnGuardar;
            CancelButton = btnCancelar;
        }

        private Control MakeValuePanel()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.Controls.Add(new Label { Text = "Valor", Dock = DockStyle.Fill }, 0, 0);
            panel.Controls.Add(new Label { Text = "Valor base comisión", Dock = DockStyle.Fill, AutoEllipsis = true }, 1, 0);
            txtValor.Dock = DockStyle.Fill;
            txtValorBase.Dock = DockStyle.Fill;
            panel.Controls.Add(txtValor, 0, 1);
            panel.Controls.Add(txtValorBase, 1, 1);
            return panel;
        }

        private static TextBox MakeTextBox(bool readOnly) => new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = readOnly,
            Font = new Font("Segoe UI", 9F),
            BackColor = readOnly ? Color.FromArgb(240, 240, 240) : Color.White
        };

        private static Button MakeButton(string text, Color color) => new Button
        {
            Text = text,
            Size = new Size(128, 38),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };

        private static void AddField(TableLayoutPanel panel, int row, string labelText, Control field)
        {
            panel.Controls.Add(new Label
            {
                Text = labelText,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, row);
            panel.Controls.Add(field, 1, row);
        }
    }
}
