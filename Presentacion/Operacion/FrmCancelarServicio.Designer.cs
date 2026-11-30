using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    partial class FrmCancelarServicio
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblTurno;
        private Label lblServicios;
        private TextBox txtServicios;
        private Label lblObservacion;
        private TextBox txtObservacion;
        private Label lblEstado;
        private Button btnConfirmar;
        private Button btnCancelar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblTurno = new Label();
            lblServicios = new Label();
            txtServicios = new TextBox();
            lblObservacion = new Label();
            txtObservacion = new TextBox();
            lblEstado = new Label();
            btnConfirmar = new Button();
            btnCancelar = new Button();
            SuspendLayout();
            //
            // lblTurno
            //
            lblTurno.AutoSize = true;
            lblTurno.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblTurno.Location = new Point(20, 18);
            lblTurno.Name = "lblTurno";
            lblTurno.Size = new Size(58, 19);
            lblTurno.TabIndex = 0;
            lblTurno.Text = "Turno:";
            //
            // lblServicios
            //
            lblServicios.AutoSize = true;
            lblServicios.Location = new Point(20, 55);
            lblServicios.Name = "lblServicios";
            lblServicios.Size = new Size(130, 15);
            lblServicios.TabIndex = 1;
            lblServicios.Text = "Servicios del turno:";
            //
            // txtServicios
            //
            txtServicios.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtServicios.Location = new Point(20, 76);
            txtServicios.Multiline = true;
            txtServicios.Name = "txtServicios";
            txtServicios.ReadOnly = true;
            txtServicios.ScrollBars = ScrollBars.Vertical;
            txtServicios.Size = new Size(470, 95);
            txtServicios.TabIndex = 2;
            //
            // lblObservacion
            //
            lblObservacion.AutoSize = true;
            lblObservacion.Location = new Point(20, 180);
            lblObservacion.Name = "lblObservacion";
            lblObservacion.Size = new Size(174, 15);
            lblObservacion.TabIndex = 3;
            lblObservacion.Text = "Observación o justificación (obligatoria):";
            //
            // txtObservacion
            //
            txtObservacion.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtObservacion.Location = new Point(20, 201);
            txtObservacion.Multiline = true;
            txtObservacion.Name = "txtObservacion";
            txtObservacion.ScrollBars = ScrollBars.Vertical;
            txtObservacion.Size = new Size(470, 64);
            txtObservacion.TabIndex = 4;
            txtObservacion.TextChanged += txtObservacion_TextChanged;
            //
            // lblEstado
            //
            lblEstado.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblEstado.Location = new Point(20, 274);
            lblEstado.Name = "lblEstado";
            lblEstado.Size = new Size(470, 40);
            lblEstado.TabIndex = 5;
            lblEstado.Text = "Cargando servicios activos del turno...";
            //
            // btnConfirmar
            //
            btnConfirmar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnConfirmar.BackColor = Color.FromArgb(192, 57, 43);
            btnConfirmar.FlatStyle = FlatStyle.Flat;
            btnConfirmar.ForeColor = Color.White;
            btnConfirmar.Location = new Point(268, 326);
            btnConfirmar.Name = "btnConfirmar";
            btnConfirmar.Size = new Size(112, 34);
            btnConfirmar.TabIndex = 6;
            btnConfirmar.Text = "Cancelar turno";
            btnConfirmar.UseVisualStyleBackColor = false;
            btnConfirmar.Click += btnConfirmar_Click;
            //
            // btnCancelar
            //
            btnCancelar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancelar.Location = new Point(390, 326);
            btnCancelar.Name = "btnCancelar";
            btnCancelar.Size = new Size(100, 34);
            btnCancelar.TabIndex = 7;
            btnCancelar.Text = "Volver";
            btnCancelar.UseVisualStyleBackColor = true;
            btnCancelar.Click += btnCancelar_Click;
            //
            // FrmCancelarServicio
            //
            AcceptButton = btnConfirmar;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(510, 380);
            Controls.Add(btnCancelar);
            Controls.Add(btnConfirmar);
            Controls.Add(lblEstado);
            Controls.Add(txtObservacion);
            Controls.Add(lblObservacion);
            Controls.Add(txtServicios);
            Controls.Add(lblServicios);
            Controls.Add(lblTurno);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmCancelarServicio";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Cancelar turno";
            Load += FrmCancelarServicio_Load;
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
