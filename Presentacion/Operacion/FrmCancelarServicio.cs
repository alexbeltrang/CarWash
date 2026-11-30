using CarWash.Controladores;
using CarWash.DTOs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    public partial class FrmCancelarServicio : CarWash.Presentacion.FormularioConTema
    {
        private readonly int idTurno;
        private readonly CajaComandosClient api = new CajaComandosClient();
        private bool procesando;
        private long idTurnoServicio;
        private int cantidadServicios;

        public FrmCancelarServicio(int idTurno)
        {
            if (idTurno <= 0) throw new ArgumentOutOfRangeException(nameof(idTurno));
            this.idTurno = idTurno;
            InitializeComponent();
            lblTurno.Text = "Turno: " + idTurno;
        }

        private async void FrmCancelarServicio_Load(object sender, EventArgs e)
        {
            btnConfirmar.Enabled = false;
            lblEstado.Text = "Cargando servicios activos del turno...";
            try
            {
                var servicios = await api.ServiciosPorTurnoAsync(idTurno, CancellationToken.None);
                if (servicios == null || servicios.Count == 0)
                {
                    lblEstado.Text = "No hay servicios activos en este turno.";
                    return;
                }
                if (servicios.Exists(servicio => servicio.IdTurnoServicio <= 0))
                    throw new InvalidDataException("La lista no contiene identificadores de servicio válidos.");

                idTurnoServicio = servicios[0].IdTurnoServicio;
                cantidadServicios = servicios.Count;
                var nombres = new List<string>();
                foreach (var servicio in servicios)
                    nombres.Add("- " + servicio.Nombre);
                txtServicios.Text = string.Join(Environment.NewLine, nombres);
                lblEstado.Text = "Se cancelarán todos los servicios. Los pagos se conservan y el saldo pendiente se condona.";
                ActualizarEstadoConfirmacion();
            }
            catch (Exception error)
            {
                lblEstado.Text = "No se pudieron cargar los servicios del turno: " + error.Message;
            }
        }

        private async void btnConfirmar_Click(object sender, EventArgs e)
        {
            var observacion = txtObservacion.Text.Trim();
            if (procesando || idTurnoServicio <= 0) return;
            if (string.IsNullOrWhiteSpace(observacion))
            {
                lblEstado.Text = "Ingrese una observación para justificar la cancelación.";
                txtObservacion.Focus();
                return;
            }
            if (MessageBox.Show(this,
                    "¿Confirma cancelar todo el turno " + idTurno + " y sus " + cantidadServicios +
                    " servicios?\nObservación: " + observacion +
                    "\nLos pagos se conservarán, no habrá devoluciones y el saldo pendiente se condonará.",
                    "Cancelar turno", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            procesando = true;
            btnConfirmar.Enabled = false;
            btnCancelar.Enabled = false;
            lblEstado.Text = "Cancelando turno...";
            try
            {
                await api.CancelarTurnoAsync(idTurnoServicio, observacion, CancellationToken.None);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception error)
            {
                lblEstado.Text = "No se pudo cancelar el turno: " + error.Message;
                ActualizarEstadoConfirmacion();
                btnCancelar.Enabled = true;
            }
            finally
            {
                procesando = false;
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void txtObservacion_TextChanged(object sender, EventArgs e) =>
            ActualizarEstadoConfirmacion();

        private void ActualizarEstadoConfirmacion() =>
            btnConfirmar.Enabled = !procesando && idTurnoServicio > 0 &&
                !string.IsNullOrWhiteSpace(txtObservacion.Text);
    }
}
