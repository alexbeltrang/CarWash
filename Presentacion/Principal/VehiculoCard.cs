using CarWash.DTOs;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion.Principal
{
    public partial class VehiculoCard : UserControl
    {
        private readonly GestionVehiculosDTO vehiculo;
        private readonly Action<GestionVehiculosDTO, string> action;
        private Button btnSalida = null!;

        public VehiculoCard(GestionVehiculosDTO vehiculo, Action<GestionVehiculosDTO, string> action)
        {
            this.vehiculo = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));
            this.action = action ?? throw new ArgumentNullException(nameof(action));
            InitializeComponent();
            lblPlaca.Text = Valor(vehiculo.Placa);
            lblCliente.Text = "Cliente: " + Valor(vehiculo.NombreCliente);
            lblTelefono.Text = "Teléfono: " + Valor(vehiculo.NumeroCelular);
            lblFecha.Text = "Ingreso: " + Valor(vehiculo.FechaHoraIngreso);
            lblTicket.Text = "Turno / ticket: " + Valor(vehiculo.NumeroTurno);
            lblOrden.Text = "Orden: " + Valor(vehiculo.NumeroOrden);
            lblMarcaTipo.Text = "Vehículo: " + Valor(vehiculo.Marca) +
                Environment.NewLine + "Tipo: " + Valor(vehiculo.TipoVehiculo);
            lblOperario.Text = "Operario: " + Valor(vehiculo.OperadorAsignado);
            lblEmpresa.Text = "Empresa: No disponible";
            lblValor.Text = "Valor: " + Valor(vehiculo.ValorCliente);
            btnSalida.Enabled = DashboardActionRouting.CanExitVehicle(vehiculo.idOperario);
        }

        public void AjustarAncho(int ancho)
        {
            Width = Math.Max(MinimumSize.Width, ancho);
            AjustarAnchoBotones();
        }

        private void AjustarAnchoBotones()
        {
            var buttonWidth = Math.Max(1,
                actions.ClientSize.Width - actions.Padding.Horizontal - 6);
            foreach (Control control in actions.Controls)
                if (control is Button button) button.Width = buttonWidth;
        }

        private static string Valor(string value) =>
            string.IsNullOrWhiteSpace(value) ? "No disponible" : value;

        private void ActionClick(object sender, EventArgs e)
        {
            if (sender is Button button) action(vehiculo, (string)button.Tag);
        }
    }
}
