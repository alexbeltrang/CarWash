using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Entidades;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    public partial class FrmActualizarEntrada : CarWash.Presentacion.FormularioConTema
    {
        private readonly int idTurno;
        private readonly TurnosController turnosController = new TurnosController();
        private readonly ServiciosController serviciosController = new ServiciosController();
        private readonly TipoVehiculoController tipoVehiculoController = new TipoVehiculoController();
        private readonly CajaComandosClient comandos = new CajaComandosClient();
        private CajaResumenDTO? resumen;
        private CajaEntradaDTO? pendiente;
        private readonly ToolTip detallesEstado = new ToolTip();
        private List<ServicioComboDTO> servicios = new List<ServicioComboDTO>();
        private Turnos turno = new Turnos();
        private bool cargando;
        private bool guardando;

        public FrmActualizarEntrada(int idTurno)
        {
            this.idTurno = idTurno;
            InitializeComponent();
            lblEstado.TextChanged += (_, _) => detallesEstado.SetToolTip(lblEstado, lblEstado.Text);
            Disposed += (_, _) => detallesEstado.Dispose();
            Load += FrmActualizarEntrada_Load;
            FormClosing += (_, args) =>
            {
                if (guardando && args.CloseReason == CloseReason.UserClosing)
                    args.Cancel = true;
            };
        }

        private async void FrmActualizarEntrada_Load(object sender, EventArgs e)
        {
            await CargarEntradaAsync();
        }

        private async Task CargarEntradaAsync()
        {
            cargando = true;
            ActualizarControles();
            try
            {
                turno = turnosController.consultaTurnoId(idTurno);
                if (turno == null || turno.IdTurno != idTurno)
                    throw new InvalidOperationException("No se pudo consultar el ingreso seleccionado.");
                resumen = await comandos.ResumenAsync(turno.idCajaDiaria, System.Threading.CancellationToken.None);
                if (IsDisposed) return;
                turno = turnosController.consultaTurnoId(idTurno);
                if (turno == null || turno.IdTurno != idTurno || turno.idCajaDiaria != resumen.IdCaja)
                    throw new InvalidOperationException("El ingreso cambio durante la consulta. Abra la entrada nuevamente.");

                var tipos = tipoVehiculoController.GetAllTipoVehiculo()
                    .Where(tipo => !tipo.IsDelete).ToList();
                cmbTipoVehiculo.DataSource = tipos;
                cmbTipoVehiculo.DisplayMember = "Nombre";
                cmbTipoVehiculo.ValueMember = "IdTipoVehiculo";

                servicios = serviciosController.CargarListaCompletaServicios();
                txtPlaca.Text = turno.Placa ?? "";
                txtCliente.Text = turno.NombreCliente ?? "";
                txtTelefono.Text = turno.NumeroCelular ?? "";
                txtCorreo.Text = turno.CorreoElectronico ?? "";
                txtMarca.Text = turno.Marca ?? "";
                txtObservaciones.Text = turno.Observaciones ?? "";
                txtValor.Text = turno.Valor.ToString("0.00");
                txtValorBase.Text = turno.ValorBaseComision.ToString("0.00");
                cmbTipoVehiculo.SelectedValue = turno.IdTipoVehiculo;

                var actuales = new HashSet<int>(serviciosController.ServiciosPorTurno(idTurno)
                    .Select(servicio => servicio.idServicio));
                CargarServicios(actuales);
                txtIdTurno.Text = idTurno.ToString();
                var actual = await comandos.ResumenAsync(turno.idCajaDiaria, System.Threading.CancellationToken.None);
                if (IsDisposed) return;
                if (actual.Revision != resumen.Revision)
                    throw new InvalidOperationException("La jornada cambio durante la consulta. Abra la entrada nuevamente.");
                if (actual.Estado != "ABIERTA")
                    throw new InvalidOperationException("La caja del ingreso no esta abierta.");
                lblEstado.Text = "";
            }
            catch (Exception error)
            {
                if (IsDisposed) return;
                lblEstado.Text = "No se pudo cargar el ingreso: " + error.Message;
                resumen = null;
            }
            finally { cargando = false; if (!IsDisposed) ActualizarControles(); }
        }

        private void CargarServicios(HashSet<int> seleccionados)
        {
            var tipoId = cmbTipoVehiculo.SelectedValue is int id ? id : turno?.IdTipoVehiculo ?? 0;
            var estabaCargando = cargando;
            cargando = true;
            try
            {
                clbServicios.Items.Clear();
                foreach (var servicio in servicios.Where(item => item.idTipoVehiculo == tipoId))
                {
                    var item = new ServicioListaDTO { idServicio = servicio.idServicio, Nombre = servicio.Nombre };
                    var index = clbServicios.Items.Add(item);
                    clbServicios.SetItemChecked(index, seleccionados.Contains(servicio.idServicio));
                }
            }
            finally { cargando = estabaCargando; }
        }

        private void cmbTipoVehiculo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando || turno == null) return;
            var elegidos = new HashSet<int>(clbServicios.CheckedItems.Cast<ServicioListaDTO>()
                .Select(servicio => servicio.idServicio));
            var typeId = cmbTipoVehiculo.SelectedValue is int id ? id : 0;
            var selection = new HashSet<int>(elegidos.Where(serviceId =>
                servicios.Any(item => item.idServicio == serviceId && item.idTipoVehiculo == typeId)));
            CargarServicios(selection);
            txtValor.Text = servicios.Where(item => item.idTipoVehiculo == typeId && selection.Contains(item.idServicio))
                .Sum(item => item.precio ?? 0).ToString("0.00");
            txtValorBase.Text = servicios.Where(item => item.idTipoVehiculo == typeId && selection.Contains(item.idServicio))
                .Sum(item => item.precioBaseComision ?? 0).ToString("0.00");
        }

        private void clbServicios_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (cargando || e.Index < 0 || e.Index >= clbServicios.Items.Count) return;
            var item = clbServicios.Items[e.Index] as ServicioListaDTO;
            var servicio = item == null ? null : servicios.FirstOrDefault(x => x.idServicio == item.idServicio);
            if (servicio == null) return;
            decimal.TryParse(txtValor.Text, out var valor);
            decimal.TryParse(txtValorBase.Text, out var baseValor);
            var factor = e.NewValue == CheckState.Checked ? 1 : -1;
            txtValor.Text = (valor + (servicio.precio ?? 0) * factor).ToString("0.00");
            txtValorBase.Text = (baseValor + (servicio.precioBaseComision ?? 0) * factor).ToString("0.00");
        }

        private async void btnGuardar_Click(object sender, EventArgs e)
        {
            if (guardando || cargando || resumen == null || (pendiente == null && !ValidarCampos())) return;
            guardando = true;
            try
            {
                var selectedServices = clbServicios.CheckedItems.Cast<ServicioListaDTO>()
                    .Select(item => item.idServicio).ToArray();
                TryParseAmount(txtValor.Text, out var valor);
                TryParseAmount(txtValorBase.Text, out var valorBase);
                pendiente = pendiente ?? new CajaEntradaDTO
                {
                    IdCaja = resumen.IdCaja,
                    RevisionEsperada = resumen.Revision,
                    NombreCliente = txtCliente.Text.Trim().ToUpperInvariant(),
                    NumeroCelular = txtTelefono.Text.Trim(),
                    CorreoElectronico = txtCorreo.Text.Trim(),
                    Marca = txtMarca.Text.Trim().ToUpperInvariant(),
                    Observaciones = txtObservaciones.Text.Trim().ToUpperInvariant(),
                    IdTipoVehiculo = Convert.ToInt32(cmbTipoVehiculo.SelectedValue),
                    Valor = CajaComandosClient.Dinero(valor),
                    ValorBaseComision = CajaComandosClient.Dinero(valorBase),
                    IdServicios = selectedServices
                };
                ActualizarControles();
                var result = await comandos.ActualizarEntradaAsync(idTurno, pendiente, System.Threading.CancellationToken.None);
                if (IsDisposed) return;
                if ((int?)result.Resultado["idTurno"] != idTurno || (int?)result.Resultado["idCaja"] != resumen.IdCaja)
                    throw new System.IO.IOException("No se confirmo el ingreso seleccionado.");
                pendiente = null;
                guardando = false;
                if ((bool?)result.Resultado["requiereNuevaCopia"] == true)
                    MessageBox.Show(this,
                        "Entrada actualizada. El ticket impreso anteriormente conserva los datos anteriores. "
                        + "En Comprobante y retiro, revise los datos e imprima una nueva copia si la necesita. "
                        + "No se genero otro turno ni otro cobro.",
                        "Entrada actualizada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (CajaHttpException error) when (error.EscrituraRechazada)
            {
                pendiente = null;
                var message = error.Code == "PAYMENT_EXISTS"
                    ? "El turno ya tiene pagos registrados. No se permite cambiar servicios, tipo ni importes."
                    : error.Message;
                lblEstado.Text = $"{error.Code} (HTTP {error.Status}): no se guardaron los cambios. {message}";
                if (error.Code == "STALE_SUMMARY" || error.Code == "CAJA_CERRADA" || error.Code == "REVISION_SOLO_CORRECCION")
                {
                    resumen = null;
                    lblEstado.Text += " Cierre y abra la entrada nuevamente para revisar su estado actual.";
                }
            }
            catch (Exception error) when (error is System.IO.IOException || error is System.Net.Http.HttpRequestException
                || error is OperationCanceledException || error is UnauthorizedAccessException)
            {
                var message = error is CajaHttpException httpError
                    ? $"{httpError.Code} (HTTP {httpError.Status}): {httpError.Message}"
                    : error.Message;
                lblEstado.Text = $"No se confirmo la actualizacion: {message} Operacion: {pendiente?.IdOperacion}. "
                    + "Guardar nuevamente consulta el resultado de la misma operacion; no genera otra.";
            }
            finally { guardando = false; if (!IsDisposed) ActualizarControles(); }
        }

        private void ActualizarControles()
        {
            var editable = !cargando && !guardando && pendiente == null;
            foreach (var control in new Control[] { txtCliente, txtTelefono, txtCorreo, txtMarca, txtObservaciones,
                txtValor, txtValorBase, cmbTipoVehiculo, clbServicios })
                control.Enabled = editable;
            btnGuardar.Enabled = !cargando && !guardando && resumen != null;
            btnCancelar.Enabled = !guardando;
        }

        private bool ValidarCampos()
        {
            if (turno == null || turno.IdTurno != idTurno || string.IsNullOrWhiteSpace(txtPlaca.Text))
                return MostrarValidacion("No se pudo verificar el ingreso seleccionado.");
            if (string.IsNullOrWhiteSpace(txtCorreo.Text) ||
                !Regex.IsMatch(txtCorreo.Text.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                return MostrarValidacion("Ingrese un correo electrónico válido.");
            if (!(cmbTipoVehiculo.SelectedValue is int tipoId) || tipoId <= 0)
                return MostrarValidacion("Seleccione un tipo de vehículo.");
            if (clbServicios.CheckedItems.Count == 0)
                return MostrarValidacion("Seleccione al menos un servicio.");
            if (!TryParseAmount(txtValor.Text, out var valor) || valor < 0 ||
                !TryParseAmount(txtValorBase.Text, out var valorBase) || valorBase < 0)
                return MostrarValidacion("Revise los valores del servicio.");
            return true;
        }

        private static bool TryParseAmount(string text, out decimal value)
        {
            value = 0;
            var input = (text ?? "").Trim();
            return Regex.IsMatch(input, @"^[0-9]+([.,][0-9]{1,2})?$") &&
                decimal.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out value);
        }

        private bool MostrarValidacion(string message)
        {
            lblEstado.Text = message;
            return false;
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
