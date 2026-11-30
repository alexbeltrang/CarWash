using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Principal
{
    partial class FrmDashboard
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;
        private Panel cardServicios;
        private Label lblServicios;
        private System.Windows.Forms.Panel cardProceso;
        private System.Windows.Forms.Panel cardPromedio;
        private System.Windows.Forms.Panel cardMasLento;
        private System.Windows.Forms.FlowLayoutPanel flpOperadores;
        private System.Windows.Forms.Button btnNuevoRegistro;
        private System.Windows.Forms.LinkLabel lblTotalCancelaciones;

        private System.Windows.Forms.Label lblTotalProceso;
        private System.Windows.Forms.Label lblPromedioTiempo;
        private System.Windows.Forms.Label lblMasLento;

        private System.Windows.Forms.FlowLayoutPanel flpVehiculos;
        private System.Windows.Forms.Label lblEstadoVehiculos;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code


        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FrmDashboard));
            this.cardServicios = new System.Windows.Forms.Panel();
            this.lblServicios = new System.Windows.Forms.Label();
            this.cardProceso = new System.Windows.Forms.Panel();
            this.lblTotalProceso = new System.Windows.Forms.Label();
            this.cardPromedio = new System.Windows.Forms.Panel();
            this.lblPromedioTiempo = new System.Windows.Forms.Label();
            this.cardMasLento = new System.Windows.Forms.Panel();
            this.lblMasLento = new System.Windows.Forms.Label();
            this.flpOperadores = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNuevoRegistro = new System.Windows.Forms.Button();
            this.lblTotalCancelaciones = new System.Windows.Forms.LinkLabel();
            this.flpVehiculos = new System.Windows.Forms.FlowLayoutPanel();
            this.lblEstadoVehiculos = new System.Windows.Forms.Label();
            this.txtBuscar = new System.Windows.Forms.TextBox();
            this.lblBuscaPlaca = new System.Windows.Forms.Label();
            this.cardServicios.SuspendLayout();
            this.cardProceso.SuspendLayout();
            this.cardPromedio.SuspendLayout();
            this.cardMasLento.SuspendLayout();
            this.SuspendLayout();
            //
            // cardServicios
            //
            this.cardServicios.BackColor = Color.White;
            this.cardServicios.Controls.Add(this.lblServicios);
            this.cardServicios.Location = new System.Drawing.Point(20, 20);
            this.cardServicios.Name = "cardServicios";
            this.cardServicios.Size = new System.Drawing.Size(300, 63);
            this.cardServicios.TabIndex = 0;
            // 
            // lblServicios
            // 
            this.lblServicios.AutoSize = true;
            this.lblServicios.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblServicios.ForeColor = Color.FromArgb(40, 40, 40);
            this.lblServicios.Location = new System.Drawing.Point(20, 14);
            this.lblServicios.Name = "lblServicios";
            this.lblServicios.Size = new System.Drawing.Size(196, 28);
            this.lblServicios.TabIndex = 0;
            this.lblServicios.Text = "Servicios Activos: 0";
            // 
            // cardProceso
            // 
            this.cardProceso.BackColor = Color.White;
            this.cardProceso.Controls.Add(this.lblTotalProceso);
            this.cardProceso.Location = new System.Drawing.Point(340, 20);
            this.cardProceso.Name = "cardProceso";
            this.cardProceso.Size = new System.Drawing.Size(300, 63);
            this.cardProceso.TabIndex = 1;
            // 
            // lblTotalProceso
            // 
            this.lblTotalProceso.AutoSize = true;
            this.lblTotalProceso.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTotalProceso.ForeColor = Color.FromArgb(40, 40, 40);
            this.lblTotalProceso.Location = new System.Drawing.Point(20, 14);
            this.lblTotalProceso.Name = "lblTotalProceso";
            this.lblTotalProceso.Size = new System.Drawing.Size(138, 28);
            this.lblTotalProceso.TabIndex = 0;
            this.lblTotalProceso.Text = "En proceso: 0";
            // 
            // cardPromedio
            // 
            this.cardPromedio.BackColor = Color.White;
            this.cardPromedio.Controls.Add(this.lblPromedioTiempo);
            this.cardPromedio.Location = new System.Drawing.Point(660, 20);
            this.cardPromedio.Name = "cardPromedio";
            this.cardPromedio.Size = new System.Drawing.Size(300, 63);
            this.cardPromedio.TabIndex = 2;
            // 
            // lblPromedioTiempo
            // 
            this.lblPromedioTiempo.AutoSize = true;
            this.lblPromedioTiempo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblPromedioTiempo.ForeColor = Color.FromArgb(40, 40, 40);
            this.lblPromedioTiempo.Location = new System.Drawing.Point(20, 14);
            this.lblPromedioTiempo.Name = "lblPromedioTiempo";
            this.lblPromedioTiempo.Size = new System.Drawing.Size(168, 28);
            this.lblPromedioTiempo.TabIndex = 0;
            this.lblPromedioTiempo.Text = "Promedio: 0 min";
            // 
            // cardMasLento
            // 
            this.cardMasLento.BackColor = Color.White;
            this.cardMasLento.Controls.Add(this.lblMasLento);
            this.cardMasLento.Location = new System.Drawing.Point(383, 380);
            this.cardMasLento.Name = "cardMasLento";
            this.cardMasLento.Size = new System.Drawing.Size(300, 63);
            this.cardMasLento.TabIndex = 3;
            this.cardMasLento.Visible = false;
            // 
            // lblMasLento
            // 
            this.lblMasLento.AutoSize = true;
            this.lblMasLento.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblMasLento.ForeColor = Color.FromArgb(40, 40, 40);
            this.lblMasLento.Location = new System.Drawing.Point(20, 14);
            this.lblMasLento.Name = "lblMasLento";
            this.lblMasLento.Size = new System.Drawing.Size(125, 28);
            this.lblMasLento.TabIndex = 0;
            this.lblMasLento.Text = "Más lento: -";
            // 
            // flpOperadores
            // 
            this.flpOperadores.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.flpOperadores.AutoScroll = true;
            this.flpOperadores.BackColor = Color.Transparent;
            this.flpOperadores.Location = new System.Drawing.Point(20, 90);
            this.flpOperadores.Name = "flpOperadores";
            this.flpOperadores.Padding = new System.Windows.Forms.Padding(15);
            this.flpOperadores.Size = new System.Drawing.Size(947, 286);
            this.flpOperadores.TabIndex = 4;
            this.flpOperadores.WrapContents = false;
            this.flpOperadores.Visible = false;
            //
            // btnNuevoRegistro
            this.btnNuevoRegistro.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnNuevoRegistro.BackColor = Color.FromArgb(21, 101, 192);
            this.btnNuevoRegistro.FlatAppearance.BorderSize = 0;
            this.btnNuevoRegistro.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNuevoRegistro.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnNuevoRegistro.ForeColor = Color.White;
            this.btnNuevoRegistro.Location = new System.Drawing.Point(759, 100);
            this.btnNuevoRegistro.Name = "btnNuevoRegistro";
            this.btnNuevoRegistro.Size = new System.Drawing.Size(200, 36);
            this.btnNuevoRegistro.TabIndex = 4;
            this.btnNuevoRegistro.Text = "Nuevo registro";
            this.btnNuevoRegistro.UseVisualStyleBackColor = false;
            this.btnNuevoRegistro.Click += new System.EventHandler(this.btnNuevoRegistro_Click);
            //
            // lblTotalCancelaciones
            //
            this.lblTotalCancelaciones.ActiveLinkColor = Color.FromArgb(21, 101, 192);
            this.lblTotalCancelaciones.AutoSize = true;
            this.lblTotalCancelaciones.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblTotalCancelaciones.LinkColor = Color.FromArgb(21, 101, 192);
            this.lblTotalCancelaciones.Location = new System.Drawing.Point(500, 145);
            this.lblTotalCancelaciones.Name = "lblTotalCancelaciones";
            this.lblTotalCancelaciones.Size = new System.Drawing.Size(450, 20);
            this.lblTotalCancelaciones.TabIndex = 9;
            this.lblTotalCancelaciones.TabStop = true;
            this.lblTotalCancelaciones.Text = "Turnos cancelados: 0 - Ver historial";
            this.lblTotalCancelaciones.Links.Add(0, this.lblTotalCancelaciones.Text.Length);
            this.lblTotalCancelaciones.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lblTotalCancelaciones_LinkClicked);
            //
            // lblEstadoVehiculos
            //
            this.lblEstadoVehiculos.AutoSize = true;
            this.lblEstadoVehiculos.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblEstadoVehiculos.ForeColor = Color.FromArgb(60, 60, 60);
            this.lblEstadoVehiculos.Location = new System.Drawing.Point(20, 145);
            this.lblEstadoVehiculos.Name = "lblEstadoVehiculos";
            this.lblEstadoVehiculos.Size = new System.Drawing.Size(151, 20);
            this.lblEstadoVehiculos.TabIndex = 8;
            this.lblEstadoVehiculos.Text = "Cargando vehículos...";
            //
            // flpVehiculos
            //
            this.flpVehiculos.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.flpVehiculos.AutoScroll = true;
            this.flpVehiculos.Anchor |= System.Windows.Forms.AnchorStyles.Bottom;
            this.flpVehiculos.BackColor = Color.FromArgb(245, 247, 250);
            this.flpVehiculos.Location = new System.Drawing.Point(20, 172);
            this.flpVehiculos.Name = "flpVehiculos";
            this.flpVehiculos.Padding = new System.Windows.Forms.Padding(4);
            this.flpVehiculos.Size = new System.Drawing.Size(939, 634);
            this.flpVehiculos.TabIndex = 5;
            this.flpVehiculos.WrapContents = true;
            // 
            // txtBuscar
            // 
            this.txtBuscar.Location = new System.Drawing.Point(133, 105);
            this.txtBuscar.MaxLength = 7;
            this.txtBuscar.Name = "txtBuscar";
            this.txtBuscar.Size = new System.Drawing.Size(100, 22);
            this.txtBuscar.TabIndex = 6;
            this.txtBuscar.BorderStyle = BorderStyle.None;
            this.txtBuscar.Font = new Font("Segoe UI", 11);
            this.txtBuscar.BackColor = Color.White;
            this.txtBuscar.Width = 150;
            this.txtBuscar.TextChanged += new System.EventHandler(this.txtBuscar_TextChanged);
            // 
            // lblBuscaPlaca
            // 
            this.lblBuscaPlaca.AutoSize = true;
            this.lblBuscaPlaca.BackColor = System.Drawing.Color.White;
            this.lblBuscaPlaca.Location = new System.Drawing.Point(20, 107);
            this.lblBuscaPlaca.Name = "lblBuscaPlaca";
            this.lblBuscaPlaca.Size = new System.Drawing.Size(99, 16);
            this.lblBuscaPlaca.TabIndex = 7;
            this.lblBuscaPlaca.Text = "Buscar x Placa:";
            // 
            // FrmDashboard
            // 
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.ClientSize = new System.Drawing.Size(979, 826);
            this.Controls.Add(this.lblBuscaPlaca);
            this.Controls.Add(this.txtBuscar);
            this.Controls.Add(this.cardServicios);
            this.Controls.Add(this.cardProceso);
            this.Controls.Add(this.cardPromedio);
            this.Controls.Add(this.btnNuevoRegistro);
            this.Controls.Add(this.lblTotalCancelaciones);
            this.Controls.Add(this.flpOperadores);
            this.Controls.Add(this.lblEstadoVehiculos);
            this.Controls.Add(this.flpVehiculos);
            this.Controls.Add(this.cardMasLento);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "FrmDashboard";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Dashboard";
            this.Load += new System.EventHandler(this.FrmDashboard_Load);
            this.cardServicios.ResumeLayout(false);
            this.cardServicios.PerformLayout();
            this.cardProceso.ResumeLayout(false);
            this.cardProceso.PerformLayout();
            this.cardPromedio.ResumeLayout(false);
            this.cardPromedio.PerformLayout();
            this.cardMasLento.ResumeLayout(false);
            this.cardMasLento.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }



        #endregion

        private TextBox txtBuscar;
        private Label lblBuscaPlaca;
    }
}
