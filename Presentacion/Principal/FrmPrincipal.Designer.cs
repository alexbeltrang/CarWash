using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Principal
{
    partial class FrmPrincipal
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FrmPrincipal));
            this.panelContent = new System.Windows.Forms.Panel();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.empresaIdentity = new System.Windows.Forms.ToolStripLabel();
            this.sistemaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.abrirCajaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.cerrarCajaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.administracionTiposVehiculoMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.administracionFormasPagoMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.serviciosPorVehiculoMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.festivosToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.plantillasWhatsAppMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.administracionOperariosMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.administracionUsuariosMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.administraciónToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.OperacionAutoLavadoToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.registrarGastoToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            this.liquidarNóminaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.operariosToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.registrarPropinaRecibidaQRToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            this.registrarValesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.asistenciaOperariosToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            this.empresaMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.facturacionMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.reporteDiarioToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.retiroMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.facturasMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.consultasToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.mocimientosToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.historialCierresToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.panelContent.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.White;
            this.panelContent.Controls.Add(this.splitContainer1);
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(0, 28);
            this.panelContent.Margin = new System.Windows.Forms.Padding(4);
            this.panelContent.Name = "panelContent";
            this.panelContent.Size = new System.Drawing.Size(1924, 1147);
            this.panelContent.TabIndex = 0;
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.Location = new System.Drawing.Point(0, 0);
            this.splitContainer1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.splitContainer1.Name = "splitContainer1";
            this.splitContainer1.Size = new System.Drawing.Size(1924, 1147);
            this.splitContainer1.SplitterDistance = 649;
            this.splitContainer1.TabIndex = 0;
            // 
            // menuStrip1
            // 
            this.menuStrip1.BackColor = System.Drawing.Color.White;
            this.menuStrip1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(49)))), ((int)(((byte)(63)))));
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.empresaIdentity,
            this.sistemaToolStripMenuItem,
            this.administraciónToolStripMenuItem,
            this.consultasToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Padding = new System.Windows.Forms.Padding(5, 2, 0, 2);
            this.menuStrip1.Size = new System.Drawing.Size(1924, 28);
            this.menuStrip1.TabIndex = 3;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // empresaIdentity
            // 
            this.empresaIdentity.Name = "empresaIdentity";
            this.empresaIdentity.Size = new System.Drawing.Size(0, 21);
            // 
            // sistemaToolStripMenuItem
            // 
            this.sistemaToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.abrirCajaToolStripMenuItem,
            this.cerrarCajaToolStripMenuItem,
            this.administracionTiposVehiculoMenu,
            this.administracionFormasPagoMenu,
            this.serviciosPorVehiculoMenu,
            this.festivosToolStripMenuItem,
            this.plantillasWhatsAppMenu,
            this.administracionOperariosMenu,
            this.administracionUsuariosMenu});
            this.sistemaToolStripMenuItem.Name = "sistemaToolStripMenuItem";
            this.sistemaToolStripMenuItem.Size = new System.Drawing.Size(73, 24);
            this.sistemaToolStripMenuItem.Text = "&Sistema";
            // 
            // abrirCajaToolStripMenuItem
            // 
            this.abrirCajaToolStripMenuItem.Name = "abrirCajaToolStripMenuItem";
            this.abrirCajaToolStripMenuItem.Size = new System.Drawing.Size(274, 24);
            this.abrirCajaToolStripMenuItem.Text = "&Abrir Caja";
            this.abrirCajaToolStripMenuItem.Click += new System.EventHandler(this.abrirCajaToolStripMenuItem_Click);
            // 
            // cerrarCajaToolStripMenuItem
            // 
            this.cerrarCajaToolStripMenuItem.Name = "cerrarCajaToolStripMenuItem";
            this.cerrarCajaToolStripMenuItem.Size = new System.Drawing.Size(274, 24);
            this.cerrarCajaToolStripMenuItem.Text = "&Cerrar Caja";
            this.cerrarCajaToolStripMenuItem.Click += new System.EventHandler(this.cerrarCajaToolStripMenuItem_Click);
            // 
            // administracionTiposVehiculoMenu
            // 
            this.administracionTiposVehiculoMenu.Name = "administracionTiposVehiculoMenu";
            this.administracionTiposVehiculoMenu.Size = new System.Drawing.Size(274, 24);
            this.administracionTiposVehiculoMenu.Text = "Tipos de vehículo";
            this.administracionTiposVehiculoMenu.Click += new System.EventHandler(this.AdministracionTiposVehiculoMenu_Click);
            // 
            // administracionFormasPagoMenu
            // 
            this.administracionFormasPagoMenu.Name = "administracionFormasPagoMenu";
            this.administracionFormasPagoMenu.Size = new System.Drawing.Size(274, 24);
            this.administracionFormasPagoMenu.Text = "Formas de pago";
            this.administracionFormasPagoMenu.Click += new System.EventHandler(this.AdministracionFormasPagoMenu_Click);
            // 
            // serviciosPorVehiculoMenu
            // 
            this.serviciosPorVehiculoMenu.Name = "serviciosPorVehiculoMenu";
            this.serviciosPorVehiculoMenu.Size = new System.Drawing.Size(274, 24);
            this.serviciosPorVehiculoMenu.Text = "Servicios por tipo de vehículo";
            this.serviciosPorVehiculoMenu.Click += new System.EventHandler(this.ServiciosPorVehiculoMenu_Click);
            // 
            // festivosToolStripMenuItem
            // 
            this.festivosToolStripMenuItem.Name = "festivosToolStripMenuItem";
            this.festivosToolStripMenuItem.Size = new System.Drawing.Size(274, 24);
            this.festivosToolStripMenuItem.Text = "Festivos";
            this.festivosToolStripMenuItem.Click += new System.EventHandler(this.FestivosMenu_Click);
            // 
            // plantillasWhatsAppMenu
            // 
            this.plantillasWhatsAppMenu.Name = "plantillasWhatsAppMenu";
            this.plantillasWhatsAppMenu.Size = new System.Drawing.Size(274, 24);
            this.plantillasWhatsAppMenu.Text = "Plantillas de WhatsApp";
            this.plantillasWhatsAppMenu.Click += new System.EventHandler(this.PlantillasWhatsAppMenu_Click);
            // 
            // administracionOperariosMenu
            // 
            this.administracionOperariosMenu.Name = "administracionOperariosMenu";
            this.administracionOperariosMenu.Size = new System.Drawing.Size(274, 24);
            this.administracionOperariosMenu.Text = "Administración de operarios";
            this.administracionOperariosMenu.Click += new System.EventHandler(this.AdministracionOperariosMenu_Click);
            // 
            // administracionUsuariosMenu
            // 
            this.administracionUsuariosMenu.Name = "administracionUsuariosMenu";
            this.administracionUsuariosMenu.Size = new System.Drawing.Size(274, 24);
            this.administracionUsuariosMenu.Text = "Administración de usuarios";
            this.administracionUsuariosMenu.Click += new System.EventHandler(this.AdministracionUsuariosMenu_Click);
            // 
            // administraciónToolStripMenuItem
            // 
            this.administraciónToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.OperacionAutoLavadoToolStripMenuItem,
            this.operariosToolStripMenuItem,
            this.empresaMenu,
            this.facturacionMenu,
            this.reporteDiarioToolStripMenuItem,
            this.retiroMenu,
            this.facturasMenu});
            this.administraciónToolStripMenuItem.Name = "administraciónToolStripMenuItem";
            this.administraciónToolStripMenuItem.Size = new System.Drawing.Size(121, 24);
            this.administraciónToolStripMenuItem.Text = "Administración";
            // 
            // OperacionAutoLavadoToolStripMenuItem
            // 
            this.OperacionAutoLavadoToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.registrarGastoToolStripMenuItem1,
            this.liquidarNóminaToolStripMenuItem});
            this.OperacionAutoLavadoToolStripMenuItem.Name = "OperacionAutoLavadoToolStripMenuItem";
            this.OperacionAutoLavadoToolStripMenuItem.Size = new System.Drawing.Size(249, 24);
            this.OperacionAutoLavadoToolStripMenuItem.Text = "Operación AutoLavado";
            // 
            // registrarGastoToolStripMenuItem1
            // 
            this.registrarGastoToolStripMenuItem1.Name = "registrarGastoToolStripMenuItem1";
            this.registrarGastoToolStripMenuItem1.Size = new System.Drawing.Size(189, 24);
            this.registrarGastoToolStripMenuItem1.Text = "&Registrar Gasto";
            this.registrarGastoToolStripMenuItem1.Click += new System.EventHandler(this.registrarGastoToolStripMenuItem1_Click);
            // 
            // liquidarNóminaToolStripMenuItem
            // 
            this.liquidarNóminaToolStripMenuItem.Name = "liquidarNóminaToolStripMenuItem";
            this.liquidarNóminaToolStripMenuItem.Size = new System.Drawing.Size(189, 24);
            this.liquidarNóminaToolStripMenuItem.Text = "&Liquidar Nómina";
            this.liquidarNóminaToolStripMenuItem.Click += new System.EventHandler(this.liquidarNóminaToolStripMenuItem_Click);
            // 
            // operariosToolStripMenuItem
            // 
            this.operariosToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.registrarPropinaRecibidaQRToolStripMenuItem1,
            this.registrarValesToolStripMenuItem,
            this.asistenciaOperariosToolStripMenuItem1});
            this.operariosToolStripMenuItem.Name = "operariosToolStripMenuItem";
            this.operariosToolStripMenuItem.Size = new System.Drawing.Size(249, 24);
            this.operariosToolStripMenuItem.Text = "&Operarios";
            // 
            // registrarPropinaRecibidaQRToolStripMenuItem1
            // 
            this.registrarPropinaRecibidaQRToolStripMenuItem1.Name = "registrarPropinaRecibidaQRToolStripMenuItem1";
            this.registrarPropinaRecibidaQRToolStripMenuItem1.Size = new System.Drawing.Size(278, 24);
            this.registrarPropinaRecibidaQRToolStripMenuItem1.Text = "Re&gistrar Propina Recibida QR";
            this.registrarPropinaRecibidaQRToolStripMenuItem1.Click += new System.EventHandler(this.registrarPropinaRecibidaQRToolStripMenuItem1_Click);
            // 
            // registrarValesToolStripMenuItem
            // 
            this.registrarValesToolStripMenuItem.Name = "registrarValesToolStripMenuItem";
            this.registrarValesToolStripMenuItem.Size = new System.Drawing.Size(278, 24);
            this.registrarValesToolStripMenuItem.Text = "&Registrar Vales";
            this.registrarValesToolStripMenuItem.Click += new System.EventHandler(this.registrarValesToolStripMenuItem_Click);
            // 
            // asistenciaOperariosToolStripMenuItem1
            // 
            this.asistenciaOperariosToolStripMenuItem1.Name = "asistenciaOperariosToolStripMenuItem1";
            this.asistenciaOperariosToolStripMenuItem1.Size = new System.Drawing.Size(278, 24);
            this.asistenciaOperariosToolStripMenuItem1.Text = "&Asistencia Operarios";
            this.asistenciaOperariosToolStripMenuItem1.Click += new System.EventHandler(this.asistenciaOperariosToolStripMenuItem1_Click);
            // 
            // empresaMenu
            // 
            this.empresaMenu.Name = "empresaMenu";
            this.empresaMenu.Size = new System.Drawing.Size(249, 24);
            this.empresaMenu.Text = "Empresa";
            this.empresaMenu.Click += new System.EventHandler(this.EmpresaMenu_Click);
            // 
            // facturacionMenu
            // 
            this.facturacionMenu.Name = "facturacionMenu";
            this.facturacionMenu.Size = new System.Drawing.Size(249, 24);
            this.facturacionMenu.Text = "Configuracion facturacion";
            this.facturacionMenu.Click += new System.EventHandler(this.FacturacionMenu_Click);
            // 
            // reporteDiarioToolStripMenuItem
            // 
            this.reporteDiarioToolStripMenuItem.Name = "reporteDiarioToolStripMenuItem";
            this.reporteDiarioToolStripMenuItem.Size = new System.Drawing.Size(249, 24);
            this.reporteDiarioToolStripMenuItem.Text = "&Reporte Diario";
            this.reporteDiarioToolStripMenuItem.Click += new System.EventHandler(this.reporteDiarioToolStripMenuItem_Click);
            // 
            // retiroMenu
            // 
            this.retiroMenu.Name = "retiroMenu";
            this.retiroMenu.Size = new System.Drawing.Size(249, 24);
            this.retiroMenu.Text = "Comprobante y retiro";
            this.retiroMenu.Click += new System.EventHandler(this.RetiroMenu_Click);
            // 
            // facturasMenu
            // 
            this.facturasMenu.Name = "facturasMenu";
            this.facturasMenu.Size = new System.Drawing.Size(249, 24);
            this.facturasMenu.Text = "Facturas";
            this.facturasMenu.Click += new System.EventHandler(this.FacturasMenu_Click);
            // 
            // consultasToolStripMenuItem
            // 
            this.consultasToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mocimientosToolStripMenuItem,
            this.historialCierresToolStripMenuItem});
            this.consultasToolStripMenuItem.Name = "consultasToolStripMenuItem";
            this.consultasToolStripMenuItem.Size = new System.Drawing.Size(84, 24);
            this.consultasToolStripMenuItem.Text = "&Consultas";
            // 
            // mocimientosToolStripMenuItem
            // 
            this.mocimientosToolStripMenuItem.Name = "mocimientosToolStripMenuItem";
            this.mocimientosToolStripMenuItem.Size = new System.Drawing.Size(202, 24);
            this.mocimientosToolStripMenuItem.Text = "&Movimientos";
            this.mocimientosToolStripMenuItem.Click += new System.EventHandler(this.mocimientosToolStripMenuItem_Click);
            // 
            // historialCierresToolStripMenuItem
            // 
            this.historialCierresToolStripMenuItem.Name = "historialCierresToolStripMenuItem";
            this.historialCierresToolStripMenuItem.Size = new System.Drawing.Size(202, 24);
            this.historialCierresToolStripMenuItem.Text = "Historial de cierres";
            this.historialCierresToolStripMenuItem.Click += new System.EventHandler(this.historialCierresToolStripMenuItem_Click);
            // 
            // FrmPrincipal
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(247)))), ((int)(((byte)(250)))));
            this.ClientSize = new System.Drawing.Size(1924, 1175);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.menuStrip1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "FrmPrincipal";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "CarWash Pro";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.FrmPrincipal_FormClosed);
            this.Load += new System.EventHandler(this.FrmPrincipal_Load);
            this.panelContent.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }


        #endregion

        private Panel panelContent;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem sistemaToolStripMenuItem;
        private ToolStripMenuItem abrirCajaToolStripMenuItem;
        private ToolStripMenuItem cerrarCajaToolStripMenuItem;
        private ToolStripMenuItem administracionTiposVehiculoMenu;
        private ToolStripMenuItem administracionFormasPagoMenu;
        private ToolStripMenuItem serviciosPorVehiculoMenu;
        private ToolStripMenuItem administracionOperariosMenu;
        private ToolStripMenuItem administracionUsuariosMenu;
        private ToolStripMenuItem festivosToolStripMenuItem;
        private ToolStripMenuItem plantillasWhatsAppMenu;
        private ToolStripMenuItem reporteDiarioToolStripMenuItem;
        private SplitContainer splitContainer1;
        private ToolStripMenuItem administraciónToolStripMenuItem;
        private ToolStripMenuItem OperacionAutoLavadoToolStripMenuItem;
        private ToolStripMenuItem consultasToolStripMenuItem;
        private ToolStripMenuItem mocimientosToolStripMenuItem;
        private ToolStripMenuItem historialCierresToolStripMenuItem;
        private ToolStripMenuItem operariosToolStripMenuItem;
        private ToolStripMenuItem registrarPropinaRecibidaQRToolStripMenuItem1;
        private ToolStripMenuItem registrarValesToolStripMenuItem;
        private ToolStripMenuItem asistenciaOperariosToolStripMenuItem1;
        private ToolStripMenuItem registrarGastoToolStripMenuItem1;
        private ToolStripMenuItem liquidarNóminaToolStripMenuItem;
        private ToolStripMenuItem empresaMenu;
        private ToolStripMenuItem facturacionMenu;
        private ToolStripMenuItem retiroMenu;
        private ToolStripMenuItem facturasMenu;
        private ToolStripLabel empresaIdentity;
    }
}