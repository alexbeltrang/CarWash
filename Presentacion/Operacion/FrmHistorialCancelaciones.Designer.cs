using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    partial class FrmHistorialCancelaciones
    {
        private System.ComponentModel.IContainer components = null;
        private DataGridView gridCancelaciones;
        private Label lblEstado;
        private Button btnAnterior;
        private Button btnSiguiente;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            gridCancelaciones = new DataGridView();
            lblEstado = new Label();
            btnAnterior = new Button();
            btnSiguiente = new Button();
            ((System.ComponentModel.ISupportInitialize)gridCancelaciones).BeginInit();
            SuspendLayout();
            //
            // gridCancelaciones
            //
            gridCancelaciones.AllowUserToAddRows = false;
            gridCancelaciones.AllowUserToDeleteRows = false;
            gridCancelaciones.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gridCancelaciones.BackgroundColor = Color.White;
            gridCancelaciones.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            gridCancelaciones.Location = new Point(16, 16);
            gridCancelaciones.MultiSelect = false;
            gridCancelaciones.Name = "gridCancelaciones";
            gridCancelaciones.ReadOnly = true;
            gridCancelaciones.RowHeadersVisible = false;
            gridCancelaciones.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridCancelaciones.Size = new Size(768, 330);
            gridCancelaciones.TabIndex = 0;
            //
            // lblEstado
            //
            lblEstado.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblEstado.AutoSize = true;
            lblEstado.Location = new Point(18, 367);
            lblEstado.Name = "lblEstado";
            lblEstado.Size = new Size(119, 15);
            lblEstado.TabIndex = 1;
            lblEstado.Text = "Cargando historial...";
            //
            // btnAnterior
            //
            btnAnterior.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnAnterior.Location = new Point(560, 357);
            btnAnterior.Name = "btnAnterior";
            btnAnterior.Size = new Size(105, 34);
            btnAnterior.TabIndex = 2;
            btnAnterior.Text = "Anterior";
            btnAnterior.UseVisualStyleBackColor = true;
            btnAnterior.Click += btnAnterior_Click;
            //
            // btnSiguiente
            //
            btnSiguiente.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSiguiente.Location = new Point(679, 357);
            btnSiguiente.Name = "btnSiguiente";
            btnSiguiente.Size = new Size(105, 34);
            btnSiguiente.TabIndex = 3;
            btnSiguiente.Text = "Siguiente";
            btnSiguiente.UseVisualStyleBackColor = true;
            btnSiguiente.Click += btnSiguiente_Click;
            //
            // FrmHistorialCancelaciones
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 408);
            Controls.Add(btnSiguiente);
            Controls.Add(btnAnterior);
            Controls.Add(lblEstado);
            Controls.Add(gridCancelaciones);
            MinimizeBox = false;
            Name = "FrmHistorialCancelaciones";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Historial de turnos cancelados";
            Load += FrmHistorialCancelaciones_Load;
            ((System.ComponentModel.ISupportInitialize)gridCancelaciones).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
