using CarWash.Controladores;
using CarWash.Database;
using CarWash.DTOs;
using CarWash.Entidades;
using CarWash.Presentacion.Operacion;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace CarWash.Presentacion.Principal
{
    public partial class FrmDashboard : CarWash.Presentacion.FormularioConTema
    {
        private readonly Timer timerMinuto = new Timer();
        private bool _formDetalleAbierto = false;
        private bool _cerrandoFormulario = false;
        private List<GestionVehiculosDTO> vehiculosProceso = new List<GestionVehiculosDTO>();
        TurnosController turnosController = new TurnosController();
        private readonly ServiciosController serviciosController = new ServiciosController();

        public FrmDashboard()
        {
            InitializeComponent();
            flpVehiculos.SizeChanged += flpVehiculos_SizeChanged;
        }


        private async void FrmDashboard_Load(object sender, EventArgs e)
        {
            AplicarSombra(cardServicios);
            AplicarSombra(cardProceso);
            AplicarSombra(cardPromedio);
            AplicarSombra(cardMasLento);

            UIHelper.RedondearPanel(cardServicios, 20);
            UIHelper.RedondearPanel(cardProceso, 20);
            UIHelper.RedondearPanel(cardPromedio, 20);
            UIHelper.RedondearPanel(cardMasLento, 20);

            timerMinuto.Interval = 10000;
            timerMinuto.Tick += TimerMinuto_Tick;
            timerMinuto.Start();

            // Fondo moderno claro
            this.BackColor = Color.FromArgb(245, 247, 250);

            CargarEstadisticas();
            cargarVehiculosEnProceso();
            CargarIndicadoresDashboard();
            await CargarTotalCancelacionesAsync();
        }


        private void CargarEstadisticas()
        {
            try
            {
                var serviciosActivosCon = turnosController.GetallActivos();

                // Servicios activos (ejemplo campo Estado = 1)
                int serviciosActivos = serviciosActivosCon.Count();

                lblServicios.Text = "Servicios Activos: " + serviciosActivos;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando estadísticas: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        private async void TimerMinuto_Tick(object sender, EventArgs e)
        {
            if (_cerrandoFormulario || IsDisposed || Disposing) return;

            timerMinuto.Stop();
            try
            {
                CargarEstadisticas();
                cargarVehiculosEnProceso();
                CargarIndicadoresDashboard();
                await CargarTotalCancelacionesAsync();
            }
            finally
            {
                if (!_cerrandoFormulario && !IsDisposed && !Disposing && IsHandleCreated)
                    timerMinuto.Start();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cerrandoFormulario = true;
            timerMinuto.Stop();
            timerMinuto.Tick -= TimerMinuto_Tick;
            timerMinuto.Dispose();
            base.OnFormClosing(e);
        }

        private void btnNuevoRegistro_Click(object sender, EventArgs e)
        {
            if (_formDetalleAbierto) return;
            _formDetalleAbierto = true;
            try
            {
                using (var form = new FrmIngresoVehiculo { CloseAfterCompletion = true })
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        CargarEstadisticas();
                        CargarIndicadoresDashboard();
                        cargarVehiculosEnProceso();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo completar el nuevo registro: " + ex.Message,
                    "Nuevo registro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { _formDetalleAbierto = false; }
        }

        private void flpVehiculos_SizeChanged(object sender, EventArgs e)
        {
            AjustarAnchoTarjetas();
        }

        private void AjustarAnchoTarjetas()
        {
            var availableWidth = flpVehiculos.ClientSize.Width
                - flpVehiculos.Padding.Horizontal
                - SystemInformation.VerticalScrollBarWidth;
            if (availableWidth <= 0) return;

            const int minimumCardWidth = 280;
            const int itemSpacing = 16;
            var columns = Math.Max(1, (availableWidth + itemSpacing) / (minimumCardWidth + itemSpacing));
            var cardWidth = Math.Max(minimumCardWidth,
                (availableWidth - columns * itemSpacing) / columns);

            flpVehiculos.SuspendLayout();
            foreach (Control control in flpVehiculos.Controls)
                if (control is VehiculoCard card) card.AjustarAncho(cardWidth);
            flpVehiculos.ResumeLayout(true);
        }


        private void cargarVehiculosEnProceso()
        {
            lblEstadoVehiculos.Text = "Cargando vehículos...";
            lblEstadoVehiculos.Update();
            try
            {
                vehiculosProceso = turnosController.VehiculosEnProceso();

                llenarTarjetas(vehiculosProceso);
            }
            catch (Exception ex)
            {
                lblEstadoVehiculos.Text = "No se pudo actualizar la lista de vehículos.";
                MessageBox.Show("Error cargando vehículos en proceso: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void llenarTarjetas(List<GestionVehiculosDTO> vehiculos)
        {
            if (flpVehiculos == null) return;
            flpVehiculos.SuspendLayout();

            foreach (Control control in flpVehiculos.Controls.Cast<Control>().ToList())
            {
                flpVehiculos.Controls.Remove(control);
                control.Dispose();
            }

            var filtro = txtBuscar.Text.Trim();
            var filtrados = string.IsNullOrWhiteSpace(filtro)
                ? vehiculos
                : vehiculos.Where(x => !string.IsNullOrEmpty(x.Placa) &&
                    x.Placa.IndexOf(filtro, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            foreach (var vehiculo in filtrados)
                flpVehiculos.Controls.Add(new VehiculoCard(vehiculo, EjecutarAccionVehiculo));

            lblEstadoVehiculos.Text = vehiculos.Count == 0
                ? "No hay vehículos en proceso."
                : filtrados.Count == 0
                    ? "No hay vehículos que coincidan con la placa."
                    : "Vehículos en proceso: " + filtrados.Count;
            flpVehiculos.ResumeLayout(true);
            AjustarAnchoTarjetas();
        }


        private void CargarIndicadoresDashboard()
        {
            var lista = turnosController.DashboardOperadores();
            lblTotalProceso.Text = "En proceso: " + lista.Count;

            if (lista.Count > 0)
            {
                lblPromedioTiempo.Text = "Promedio: " +
                    lista.Average(x => x.MinutosTranscurridos).ToString("0") + " min";

                lblMasLento.Text = "Más lento: " + lista.First().NombreOperador;
            }
            else
            {
                lblPromedioTiempo.Text = "Promedio: 0 min";
                lblMasLento.Text = "Más lento: -";
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            llenarTarjetas(vehiculosProceso ?? new List<GestionVehiculosDTO>());
        }

        private async void lblTotalCancelaciones_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            if (_formDetalleAbierto) return;
            _formDetalleAbierto = true;
            try
            {
                using (var form = new FrmHistorialCancelaciones())
                    form.ShowDialog(this);
                await CargarTotalCancelacionesAsync();
            }
            finally { _formDetalleAbierto = false; }
        }

        private async Task CargarTotalCancelacionesAsync()
        {
            try
            {
                var result = await new CajaComandosClient().CancelacionesAsync(
                    1, 1, System.Threading.CancellationToken.None);
                EstablecerTextoHistorial("Turnos cancelados: " + result.Total + " - Ver historial");
            }
            catch (Exception error)
            {
                EstablecerTextoHistorial("Historial no disponible: " + error.Message + " - Ver historial");
            }
        }

        private void EstablecerTextoHistorial(string text)
        {
            lblTotalCancelaciones.Text = text;
            lblTotalCancelaciones.Links.Clear();
            if (text.Length > 0) lblTotalCancelaciones.Links.Add(0, text.Length);
        }

        private async void EjecutarAccionVehiculo(GestionVehiculosDTO vehiculo, string accion)
        {
            if (vehiculo == null || vehiculo.IdTurno <= 0) return;
            if (_formDetalleAbierto) return;
            if (!DashboardActionRouting.TryParse(accion, out var action)) return;
            if (action == DashboardVehicleAction.Exit &&
                !DashboardActionRouting.CanExitVehicle(vehiculo.idOperario)) return;
            _formDetalleAbierto = true;

            try
            {
                var handlers = new DashboardActionHandlers<GestionVehiculosDTO>(
                    exit: (selected, turnId) => Task.FromResult(
                        AbrirFormulario(new FrmGestionDetalleVehiculo(turnId))),
                    updateEntry: (selected, turnId) => Task.FromResult(
                        AbrirFormulario(new FrmActualizarEntrada(turnId))),
                    changeOperator: (selected, turnId) => Task.FromResult(
                        AbrirFormulario(new FrmGestionDetalleVehiculo(turnId, true))),
                    printTicket: async (selected, turnId) =>
                    {
                        await ImprimirTicketIngresoAsync(selected, turnId);
                        return DashboardActionOutcome.NotApplicable;
                    },
                    incomingMessage: (selected, turnId) =>
                        PrepararMensajeIngresoAsync(selected, turnId),
                    readyMessage: (selected, turnId) =>
                        PrepararMensajeSalidaAsync(selected, turnId),
                    endOfDayReminder: (selected, turnId) =>
                        PrepararRecordatorioFinJornadaAsync(selected, turnId),
                    cancelService: (selected, turnId) => Task.FromResult(
                        AbrirFormulario(new FrmCancelarServicio(turnId))));

                var result = await DashboardActionRouting.DispatchAsync(
                    vehiculo, vehiculo.IdTurno, accion, handlers);
                if (result.Outcome == DashboardActionOutcome.Failed)
                {
                    var message = result.Error == null
                        ? "No se pudo completar la acción."
                        : "No se pudo completar la acción: " + result.Error.Message;
                    MessageBox.Show(this, message, "Acción del vehículo",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (DashboardActionRouting.ShouldRefreshDashboard(action, result))
                {
                    cargarVehiculosEnProceso();
                    await CargarTotalCancelacionesAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo completar la acción: " + ex.Message,
                    "Acción del vehículo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { _formDetalleAbierto = false; }
        }

        private async Task<DashboardActionOutcome> PrepararMensajeSalidaAsync(
            GestionVehiculosDTO vehiculo,
            int turnId)
        {
            var recibo = await ConsultarReciboPendienteAsync(turnId);
            if (recibo == null) return DashboardActionOutcome.NotApplicable;
            var plantilla = await CargarPlantillaActivaAsync("VEHICULO_LISTO");
            var mensaje = WhatsAppManualTemplateRenderer.Render(plantilla.Contenido,
                new Dictionary<string, string?>
                {
                    ["NombreCliente"] = recibo.Cliente ?? "",
                    ["NombreAutolavado"] = EmpresaController.Actual?.NombreComercial ?? "",
                    ["Placa"] = recibo.Placa
                });
            using (var dialog = new FrmMensajeWhatsApp(vehiculo.NumeroCelular, mensaje))
                return DashboardActionRouting.FromDialogResult(dialog.ShowDialog(this) == DialogResult.OK);
        }

        private DashboardActionOutcome AbrirFormulario(Form form)
        {
            using (form)
                return DashboardActionRouting.FromDialogResult(
                    form.ShowDialog(this) == DialogResult.OK);
        }

        private async Task ImprimirTicketIngresoAsync(GestionVehiculosDTO vehiculo, int turnId)
        {
            var servicios = serviciosController.ServiciosPorTurno(turnId);
            if (servicios == null || servicios.Count == 0)
            {
                MessageBox.Show(this, "No se encontraron servicios para el ingreso seleccionado.",
                    "Ticket de ingreso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var job = await new RetiroVehiculosController().ImprimirIngresoAsync(
                turnId, servicios.Select(s => s.idServicio).ToArray(),
                System.Threading.CancellationToken.None);
            var status = job.Estado == "FAILED" || job.Estado == "UNKNOWN"
                ? "No se confirmó la impresión. Consulte Comprobante y retiro."
                : job.Estado == "SUBMITTED"
                    ? "Solicitud enviada a " + job.Impresora + "; la salida de papel no está confirmada."
                    : "Solicitud de impresión: " + job.Estado + ".";
            MessageBox.Show(this, status, "Ticket de ingreso", MessageBoxButtons.OK,
                job.Estado == "FAILED" || job.Estado == "UNKNOWN" ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private async Task<DashboardActionOutcome> PrepararMensajeIngresoAsync(
            GestionVehiculosDTO vehiculo,
            int turnId)
        {
            var recibo = await ConsultarReciboPendienteAsync(turnId);
            if (recibo == null) return DashboardActionOutcome.NotApplicable;

            var empresa = EmpresaController.Actual;
            var encabezado = empresa == null ? "" : string.Join(Environment.NewLine,
                new[] { empresa.NombreComercial, empresa.RazonSocial,
                    string.IsNullOrWhiteSpace(empresa.Nit) ? null : "NIT: " + empresa.Nit + "-" + empresa.DigitoVerificacion,
                    empresa.Direccion,
                    string.Join(" / ", new[] { empresa.Municipio, empresa.Departamento, empresa.Pais }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    string.IsNullOrWhiteSpace(empresa.Telefono) ? null : "Teléfono: " + empresa.Telefono,
                    empresa.Correo, empresa.ResponsabilidadesTributarias }
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
            var servicios = string.Join(Environment.NewLine,
                recibo.Servicios.Select(s => "✅ " + s.Nombre + ": " + s.Precio.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("es-CO"))));
            var plantilla = await CargarPlantillaActivaAsync("INGRESO");
            var cuerpo = WhatsAppManualTemplateRenderer.Render(plantilla.Contenido,
                new Dictionary<string, string?>
                {
                    ["NombreCliente"] = recibo.Cliente ?? "",
                    ["NombreAutolavado"] = empresa?.NombreComercial ?? "",
                    ["Placa"] = recibo.Placa,
                    ["Marca"] = recibo.Marca ?? "",
                    ["Servicios"] = servicios,
                    ["Total"] = recibo.Total.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("es-CO")),
                    ["CodigoRetiro"] = recibo.Codigo
                });
            var mensaje = string.Join(Environment.NewLine + Environment.NewLine,
                new[] { encabezado, cuerpo }.Where(x => !string.IsNullOrWhiteSpace(x)));

            using (var dialog = new FrmMensajeWhatsApp(vehiculo.NumeroCelular, mensaje))
                return DashboardActionRouting.FromDialogResult(
                    dialog.ShowDialog(this) == DialogResult.OK);
        }

        private async Task<DashboardActionOutcome> PrepararRecordatorioFinJornadaAsync(
            GestionVehiculosDTO vehiculo,
            int turnId)
        {
            var recibo = await ConsultarReciboPendienteAsync(turnId);
            if (recibo == null) return DashboardActionOutcome.NotApplicable;
            var plantilla = await CargarPlantillaActivaAsync("RECORDATORIO_FIN_JORNADA");
            var mensaje = WhatsAppManualTemplateRenderer.Render(plantilla.Contenido,
                new Dictionary<string, string?>
                {
                    ["NombreCliente"] = recibo.Cliente ?? "",
                    ["NombreAutolavado"] = EmpresaController.Actual?.NombreComercial ?? "",
                    ["Placa"] = recibo.Placa
                });
            using (var dialog = new FrmMensajeWhatsApp(vehiculo.NumeroCelular, mensaje))
                return DashboardActionRouting.FromDialogResult(dialog.ShowDialog(this) == DialogResult.OK);
        }

        private async Task<CarWash.DTOs.ComprobanteRetiroDTO?> ConsultarReciboPendienteAsync(int turnId)
        {
            var recibo = await new RetiroVehiculosController().ConsultarAsync(
                turnId, System.Threading.CancellationToken.None);
            if (!DashboardActionRouting.IsTurnPending(turnId, recibo.IdTurno, recibo.EntregadoEn))
            {
                MessageBox.Show(this, "El vehículo ya no está pendiente. No se preparó el mensaje.",
                    "WhatsApp manual", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            return recibo;
        }

        private async Task<PlantillaWhatsAppManualDTO> CargarPlantillaActivaAsync(string tipo)
        {
            var plantillas = await new PlantillasWhatsAppManualController()
                .ConsultarActivasAsync(System.Threading.CancellationToken.None);
            return plantillas.SingleOrDefault(plantilla =>
                       string.Equals(plantilla.Tipo, tipo, StringComparison.Ordinal))
                   ?? throw new InvalidOperationException(
                       "No hay una plantilla activa para " + tipo + ". Revise la administración de plantillas.");
        }

        private void AplicarSombra(Panel panel)
        {
            panel.BorderStyle = BorderStyle.None;
            panel.Padding = new Padding(5);
        }

    }
}
