using CarWash.Controladores;
using CarWash.DTOs;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Operacion
{
    public partial class FrmHistorialCancelaciones : CarWash.Presentacion.FormularioConTema
    {
        private const int PageSize = 50;
        private readonly CajaComandosClient api = new CajaComandosClient();
        private int page = 1;
        private long total;

        public FrmHistorialCancelaciones()
        {
            InitializeComponent();
            ConfigurarColumnas();
        }

        private async void FrmHistorialCancelaciones_Load(object sender, EventArgs e)
        {
            await CargarPaginaAsync(1);
        }

        private async void btnAnterior_Click(object sender, EventArgs e)
        {
            if (page > 1) await CargarPaginaAsync(page - 1);
        }

        private async void btnSiguiente_Click(object sender, EventArgs e)
        {
            var pages = Math.Max(1L, (total + PageSize - 1) / PageSize);
            if (page < pages) await CargarPaginaAsync(page + 1);
        }

        private async Task CargarPaginaAsync(int requestedPage)
        {
            btnAnterior.Enabled = false;
            btnSiguiente.Enabled = false;
            lblEstado.Text = "Cargando historial...";
            try
            {
                var result = await api.CancelacionesAsync(requestedPage, PageSize, CancellationToken.None);
                if (result == null || result.Page != requestedPage || result.Items == null)
                    throw new InvalidOperationException("La respuesta del historial no es válida.");

                page = result.Page;
                total = result.Total;
                gridCancelaciones.DataSource = CrearFilas(result.Items);
                var pages = Math.Max(1L, (total + PageSize - 1) / PageSize);
                lblEstado.Text = "Página " + page + " de " + pages + " - Total: " + total;
                btnAnterior.Enabled = page > 1;
                btnSiguiente.Enabled = page < pages;
            }
            catch (Exception error)
            {
                lblEstado.Text = "No se pudo cargar el historial: " + error.Message;
            }
        }

        private void ConfigurarColumnas()
        {
            gridCancelaciones.AutoGenerateColumns = false;
            gridCancelaciones.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Servicios",
                HeaderText = "Servicios cancelados",
                Width = 210
            });
            gridCancelaciones.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Turno",
                HeaderText = "Turno",
                Width = 150
            });
            gridCancelaciones.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Observacion",
                HeaderText = "Observación",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });
            gridCancelaciones.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "SaldoCondonado",
                HeaderText = "Saldo condonado",
                Width = 150
            });
            gridCancelaciones.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "FechaLocal",
                HeaderText = "Fecha y hora local",
                Width = 190
            });
        }

        private static List<CancelacionFila> CrearFilas(List<TurnoCancelacionDTO> items)
        {
            var filas = new List<CancelacionFila>();
            foreach (var item in items)
            {
                var nombres = new List<string>();
                foreach (var servicio in item.Servicios)
                    nombres.Add(servicio.NombreServicio);
                filas.Add(new CancelacionFila
                {
                    Servicios = string.Join(", ", nombres),
                    Turno = string.IsNullOrWhiteSpace(item.NumeroTurno)
                        ? item.IdTurno.ToString(CultureInfo.CurrentCulture)
                        : item.NumeroTurno,
                    Observacion = item.Observacion,
                    SaldoCondonado = item.SaldoPendienteAnulado.ToString("C2", CultureInfo.GetCultureInfo("es-CO")),
                    FechaLocal = item.FechaHoraCancelacionUtc
                        .ToLocalTime()
                        .ToString("g", CultureInfo.CurrentCulture)
                });
            }
            return filas;
        }

        private sealed class CancelacionFila
        {
            public string Servicios { get; set; } = string.Empty;
            public string Turno { get; set; } = string.Empty;
            public string Observacion { get; set; } = string.Empty;
            public string SaldoCondonado { get; set; } = string.Empty;
            public string FechaLocal { get; set; } = string.Empty;
        }
    }
}
