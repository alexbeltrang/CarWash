using CarWash.Controladores;
using CarWash.DTOs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Consultas
{
    public sealed class FrmHistorialCierres : CarWash.Presentacion.FormularioConTema
    {
        private readonly CajaComandosClient comandos = new CajaComandosClient();
        private readonly CancellationTokenSource vida = new CancellationTokenSource();
        private readonly DateTimePicker fechaDesde = new DateTimePicker();
        private readonly DateTimePicker fechaHasta = new DateTimePicker();
        private readonly NumericUpDown pagina = new NumericUpDown();
        private readonly Button consultar = new Button();
        private readonly Button anterior = new Button();
        private readonly Button siguiente = new Button();
        private readonly Button verDetalle = new Button();
        private readonly TextBox buscar = new TextBox();
        private readonly DataGridView cierres = new DataGridView();
        private readonly Label estado = new Label();
        private List<CierreListado> filasPagina = new List<CierreListado>();
        private bool ocupado;
        private CajaPaginaDTO<CajaCierreVersionDTO>? resultado;
        private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CO");

        public FrmHistorialCierres()
        {
            if (!CarWash.Utilidades.clsConnection.EsAdministrador)
                throw new System.Security.SecurityException("Solo el perfil Administrador puede consultar cierres históricos.");

            Text = "Historial de cierres de caja";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(1000, 620);
            Size = new Size(1280, 760);
            BuildLayout();
            Load += async (_, __) => await CargarCierresAsync();
        }

        private void BuildLayout()
        {
            var title = new Label
            {
                Text = "HISTORIAL DE CIERRES DE CAJA",
                Dock = DockStyle.Top,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                BackColor = Color.FromArgb(217, 239, 249),
                ForeColor = Color.FromArgb(15, 76, 129),
                Padding = new Padding(12, 0, 0, 0)
            };

            var filters = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(10, 8, 10, 4),
            };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            var dateActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
            fechaDesde.Format = DateTimePickerFormat.Short;
            fechaDesde.Value = new DateTime(2000, 1, 1);
            fechaDesde.Width = 115;
            fechaHasta.Format = DateTimePickerFormat.Short;
            fechaHasta.Value = DateTime.Today;
            fechaHasta.Width = 115;
            pagina.Minimum = 1;
            pagina.Maximum = 1_000_000;
            pagina.Width = 70;
            consultar.Text = "Consultar";
            consultar.Width = 105;
            anterior.Text = "Anterior";
            anterior.Width = 85;
            siguiente.Text = "Siguiente";
            siguiente.Width = 90;
            verDetalle.Text = "Ver detalle";
            verDetalle.Width = 105;
            buscar.Dock = DockStyle.Fill;
            buscar.Margin = new Padding(4, 5, 4, 5);
            buscar.TextChanged += (_, __) => AplicarFiltro();
            verDetalle.Enabled = false;
            consultar.Click += async (_, __) =>
            {
                pagina.Value = 1;
                await CargarCierresAsync();
            };
            anterior.Click += async (_, __) =>
            {
                if (pagina.Value > 1)
                {
                    pagina.Value--;
                    await CargarCierresAsync();
                }
            };
            siguiente.Click += async (_, __) =>
            {
                if (resultado != null && pagina.Value * resultado.TamanoPagina < resultado.TotalCount)
                {
                    pagina.Value++;
                    await CargarCierresAsync();
                }
            };
            verDetalle.Click += async (_, __) => await AbrirDetalleSeleccionadoAsync();
            dateActions.Controls.AddRange(new Control[]
            {
                new Label { Text = "Desde", AutoSize = true, Padding = new Padding(0, 7, 0, 0) },
                fechaDesde,
                new Label { Text = "Hasta", AutoSize = true, Padding = new Padding(8, 7, 0, 0) },
                fechaHasta,
                consultar,
                anterior,
                new Label { Text = "Página", AutoSize = true, Padding = new Padding(8, 7, 0, 0) },
                pagina,
                siguiente
            });
            filters.Controls.Add(dateActions, 0, 0);
            filters.Controls.Add(new Label
            {
                Text = "Buscar",
                Dock = DockStyle.Right,
                Width = 52,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 6, 0)
            }, 0, 1);
            filters.Controls.Add(buscar, 1, 1);
            filters.Controls.Add(verDetalle, 1, 0);
            verDetalle.Anchor = AnchorStyles.Right | AnchorStyles.Top;

            cierres.Dock = DockStyle.Fill;
            cierres.ReadOnly = true;
            cierres.AllowUserToAddRows = false;
            cierres.AllowUserToDeleteRows = false;
            cierres.AllowUserToResizeRows = false;
            cierres.MultiSelect = false;
            cierres.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            cierres.AutoGenerateColumns = false;
            cierres.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            cierres.RowHeadersVisible = false;
            cierres.BackgroundColor = Color.White;
            cierres.ColumnHeadersHeight = 34;
            cierres.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(15, 76, 129);
            cierres.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            cierres.EnableHeadersVisualStyles = false;
            cierres.DefaultCellStyle.ForeColor = Color.FromArgb(35, 49, 63);
            cierres.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 239, 249);
            cierres.DefaultCellStyle.SelectionForeColor = Color.FromArgb(35, 49, 63);
            cierres.RowTemplate.Height = 36;
            cierres.Columns.Add(TextColumn(nameof(CierreListado.CierreId), "Cierre ID", 7));
            cierres.Columns.Add(TextColumn(nameof(CierreListado.FechaDesde), "Fecha desde", 14));
            cierres.Columns.Add(TextColumn(nameof(CierreListado.FechaHasta), "Fecha hasta", 14));
            cierres.Columns.Add(TextColumn(nameof(CierreListado.IngresosCobrados), "Ingresos cobrados", 15));
            cierres.Columns.Add(TextColumn(nameof(CierreListado.VersionTexto), "Versión / estado", 12));
            cierres.Columns.Add(TextColumn(nameof(CierreListado.Responsable), "Responsable", 14));
            cierres.Columns.Add(new DataGridViewButtonColumn
            {
                Name = "VerDetalle",
                HeaderText = "",
                Text = "Ver cierre de caja",
                UseColumnTextForButtonValue = true,
                FillWeight = 15,
                FlatStyle = FlatStyle.Flat
            });
            cierres.Columns["VerDetalle"].DefaultCellStyle.BackColor = Color.FromArgb(15, 118, 190);
            cierres.Columns["VerDetalle"].DefaultCellStyle.ForeColor = Color.White;
            cierres.CellContentClick += async (_, args) =>
            {
                if (args.RowIndex >= 0 && cierres.Columns[args.ColumnIndex].Name == "VerDetalle")
                {
                    cierres.Rows[args.RowIndex].Selected = true;
                    await AbrirDetalleSeleccionadoAsync();
                }
            };
            cierres.CellDoubleClick += async (_, args) =>
            {
                if (args.RowIndex >= 0) await AbrirDetalleSeleccionadoAsync();
            };
            cierres.SelectionChanged += (_, __) => verDetalle.Enabled = !ocupado && cierres.SelectedRows.Count == 1;
            cierres.KeyDown += async (_, args) =>
            {
                if (args.KeyCode == Keys.Enter && cierres.SelectedRows.Count == 1)
                {
                    args.Handled = true;
                    args.SuppressKeyPress = true;
                    await AbrirDetalleSeleccionadoAsync();
                }
            };

            estado.Dock = DockStyle.Bottom;
            estado.Height = 42;
            estado.TextAlign = ContentAlignment.MiddleLeft;
            estado.Padding = new Padding(12, 0, 0, 0);

            Controls.Add(cierres);
            Controls.Add(estado);
            Controls.Add(filters);
            Controls.Add(title);
        }

        private static DataGridViewTextBoxColumn TextColumn(string property, string title, float fillWeight)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = title,
                Name = property,
                FillWeight = fillWeight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private async Task CargarCierresAsync()
        {
            if (ocupado || vida.IsCancellationRequested) return;
            if (fechaDesde.Value.Date > fechaHasta.Value.Date)
            {
                MessageBox.Show(this, "La fecha inicial no puede ser posterior a la fecha final.",
                    "Rango de fechas inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ocupado = true;
            ActualizarControles();
            try
            {
                resultado = await comandos.CierresAsync(fechaDesde.Value.Date, fechaHasta.Value.Date,
                    (int)pagina.Value, vida.Token);
                if (IsDisposed || vida.IsCancellationRequested) return;
                filasPagina = resultado.Items.Select(row => new CierreListado
                {
                    Version = row,
                    CierreId = row.IdCaja + (row.Version > 0 ? " / v" + row.Version : " / legado"),
                    FechaDesde = LeerFecha(row.Snapshot, "Resumen", "Periodo", "Desde")
                        ?? LeerFecha(row.Snapshot, "fechaApertura") ?? "Desconocido",
                    FechaHasta = LeerFecha(row.Snapshot, "Resumen", "Periodo", "Hasta")
                        ?? LeerFecha(row.Snapshot, "fechaCierre") ?? "Desconocido",
                    IngresosCobrados = FormatearIngresosCobrados(row.Snapshot),
                    VersionTexto = row.EnRevision ? "En revisión" : row.Vigente ? "Vigente" : "Reemplazada",
                    Responsable = row.Responsable ?? "Desconocido",
                }).ToList();
                AplicarFiltro();
                cierres.ClearSelection();
                var pages = Math.Max(1, (int)Math.Ceiling((double)resultado.TotalCount / resultado.TamanoPagina));
                pagina.Maximum = Math.Max(pages, (int)pagina.Value);
                estado.Text = $"Mostrando {filasPagina.Count} cierres en esta página; {resultado.TotalCount} en total. Página {resultado.Pagina} de {pages}.";
                var invalidSources = resultado.FuentesInvalidas;
                if (invalidSources != null && invalidSources.Count > 0)
                    estado.Text += " Fuentes no verificables: " + string.Join("; ",
                        invalidSources.Select(source => source.Fuente + " #" + source.Id + ": " + source.Codigo));
            }
            catch (Exception error)
            {
                if (IsDisposed || vida.IsCancellationRequested) return;
                resultado = null;
                cierres.DataSource = null;
                estado.Text = "No se pudo consultar el historial: " + error.Message;
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed) ActualizarControles();
            }
        }

        private void ActualizarControles()
        {
            if (IsDisposed || Disposing) return;
            var canPage = !ocupado && resultado != null;
            fechaDesde.Enabled = fechaHasta.Enabled = consultar.Enabled = pagina.Enabled = buscar.Enabled = !ocupado;
            anterior.Enabled = canPage && pagina.Value > 1;
            siguiente.Enabled = canPage && pagina.Value * resultado!.TamanoPagina < resultado.TotalCount;
            verDetalle.Enabled = !ocupado && cierres.SelectedRows.Count == 1;
            cierres.Enabled = !ocupado;
        }

        private void AplicarFiltro()
        {
            var search = buscar.Text.Trim();
            var filtered = string.IsNullOrEmpty(search)
                ? filasPagina
                : filasPagina.Where(row =>
                    row.CierreId.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || row.FechaDesde.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || row.FechaHasta.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || row.IngresosCobrados.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || row.Responsable.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || row.VersionTexto.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            cierres.DataSource = filtered.ToList();
            if (resultado != null)
                estado.Text = $"Mostrando {filtered.Count} cierres en esta página; {resultado.TotalCount} en total. Página {resultado.Pagina}.";
        }

        private static string? LeerFecha(JObject snapshot, params string[] path)
        {
            JToken? value = snapshot;
            foreach (var segment in path)
                value = value is JObject obj ? obj.GetValue(segment, StringComparison.OrdinalIgnoreCase) : null;
            if (value == null || value.Type == JTokenType.Null) return null;
            var text = value.Type == JTokenType.Date
                ? value.Value<DateTimeOffset>().ToLocalTime().ToString("g", Cultura)
                : value.ToString();
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
                return date.ToLocalTime().ToString("g", Cultura);
            return text;
        }

        private static string FormatearIngresosCobrados(JObject snapshot)
        {
            var incomeRows = snapshot.SelectToken("Resumen.CobrosPorMedio", false) as JArray;
            if (incomeRows != null)
            {
                var total = incomeRows.OfType<JObject>()
                    .Sum(row => LeerDecimal(row["Importe"] ?? row["importe"]));
                return total.ToString("C0", Cultura);
            }

            var legacyIncome = new[]
            {
                snapshot["totalIngresosEfectivo"],
                snapshot["totalIngresosTransferencias"],
                snapshot["totalIngresosDatafono"]
            };
            if (legacyIncome.Any(value => value != null))
                return legacyIncome.Sum(LeerDecimal).ToString("C0", Cultura);

            return "No archivado";
        }

        private static decimal LeerDecimal(JToken? value)
        {
            if (value == null || value.Type == JTokenType.Null) return 0m;
            return decimal.TryParse(value.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                ? amount
                : 0m;
        }

        private async Task AbrirDetalleSeleccionadoAsync()
        {
            if (ocupado || cierres.SelectedRows.Count != 1
                || !(cierres.SelectedRows[0].DataBoundItem is CierreListado selection))
                return;

            ocupado = true;
            ActualizarControles();
            try
            {
                var detail = await comandos.CierreAsync(selection.Version.IdCaja, selection.Version.Version, vida.Token);
                if (vida.IsCancellationRequested || IsDisposed) return;
                using (var dialog = new FrmDetalleCierreHistorico(detail))
                    dialog.ShowDialog(this);
            }
            catch (Exception error)
            {
                if (!IsDisposed && !vida.IsCancellationRequested)
                    MessageBox.Show(this, error.Message, "No se pudo cargar el detalle",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed) ActualizarControles();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                vida.Cancel();
                vida.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class CierreListado
        {
            public CajaCierreVersionDTO Version { get; set; } = new CajaCierreVersionDTO();
            public string CierreId { get; set; } = "";
            public string FechaDesde { get; set; } = "";
            public string FechaHasta { get; set; } = "";
            public string IngresosCobrados { get; set; } = "";
            public string VersionTexto { get; set; } = "";
            public string Responsable { get; set; } = "";
        }
    }

    internal sealed class FrmDetalleCierreHistorico : Form
    {
        private readonly CajaCierreVersionDTO cierre;
        private readonly JObject snapshot;
        private readonly JObject? reporteAutolavado;
        private readonly DataGridView valores = new DataGridView();
        private readonly List<CierreValor> filas;
        private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CO");
        private static readonly Dictionary<string, string> Etiquetas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["snapshotVersion"] = "Versión del snapshot",
            ["idCaja"] = "Jornada",
            ["estado"] = "Estado",
            ["revision"] = "Revisión",
            ["periodo"] = "Periodo",
            ["desde"] = "Desde",
            ["hasta"] = "Hasta",
            ["zona"] = "Zona horaria",
            ["apertura"] = "Saldo de apertura",
            ["cobrosPorMedio"] = "Ingresos por medio de pago",
            ["gastosPorMedio"] = "Gastos por medio de pago",
            ["valesPorMedio"] = "Vales por medio de pago",
            ["propinasTransferencia"] = "Propinas por QR",
            ["propinasEntregadasEfectivo"] = "Propinas entregadas en efectivo",
            ["efectivoEsperado"] = "Efectivo esperado",
            ["efectivoContado"] = "Efectivo contado",
            ["diferencia"] = "Diferencia",
            ["justificacionDiferencia"] = "Justificación de diferencia",
            ["responsable"] = "Responsable",
            ["confirmadoEnUtc"] = "Fecha de confirmación",
            ["confirmadoPorId"] = "Usuario que confirmó",
            ["movimientos"] = "Movimientos",
            ["gastos"] = "Gastos",
            ["vales"] = "Vales",
            ["propinas"] = "Propinas",
            ["fuentesInvalidas"] = "Fuentes no verificables",
            ["discrepanciasAcumulados"] = "Discrepancias de acumulados",
            ["nombre"] = "Nombre",
            ["categoria"] = "Categoría",
            ["importe"] = "Importe",
            ["concepto"] = "Concepto",
            ["motivo"] = "Motivo",
            ["fecha"] = "Fecha",
            ["id"] = "Identificador",
            ["idTurno"] = "Turno",
            ["idOperario"] = "Operario",
            ["idFormaPago"] = "Medio de pago",
            ["naturaleza"] = "Naturaleza",
            ["creditoPendiente"] = "Crédito pendiente",
            ["totalFinalDeclarado"] = "Total final declarado",
            ["efectivoProyectado"] = "Efectivo proyectado",
            ["diferenciaDocumental"] = "Diferencia documental",
            ["procedenciaDeclarado"] = "Origen del valor declarado",
            ["procedenciaProyectado"] = "Origen del valor proyectado",
            ["procedenciaContado"] = "Origen del valor contado",
            ["origen"] = "Origen",
            ["vigente"] = "Versión vigente",
            ["enRevision"] = "En revisión"
        };

        public FrmDetalleCierreHistorico(CajaCierreVersionDTO cierre)
        {
            this.cierre = cierre ?? throw new ArgumentNullException(nameof(cierre));
            Text = $"Detalle del cierre - Jornada #{cierre.IdCaja}, versión {cierre.Version}";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(760, 580);
            Size = new Size(920, 760);
            snapshot = cierre.Snapshot ?? new JObject();
            reporteAutolavado = snapshot["reporteAutolavado"] as JObject;
            filas = Aplanar(snapshot);
            BuildLayout();
        }

        private void BuildLayout()
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 4,
                Padding = new Padding(12),
                BackColor = Color.White
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            AddHeaderValue(header, 0, "Jornada", "#" + cierre.IdCaja);
            AddHeaderValue(header, 1, "Versión", cierre.Version.ToString(Cultura) + (cierre.Vigente ? " (vigente)" : " (reemplazada)"));
            AddHeaderValue(header, 2, "Estado", cierre.EnRevision ? "En revisión" : "Cerrado");
            AddHeaderValue(header, 3, "Origen", cierre.Origen == "LEGADO_NO_VERIFICADO" ? "Legado no verificado" : "Verificado");
            AddHeaderValue(header, 4, "Responsable", cierre.Responsable ?? "Desconocido");
            AddHeaderValue(header, 5, "Confirmado", cierre.ConfirmadoEnUtc?.ToLocalTime().ToString("g", Cultura) ?? "Desconocido");
            AddHeaderValue(header, 6, "Efectivo contado", FormatearDinero(cierre.EfectivoContado));
            AddHeaderValue(header, 7, "Diferencia", FormatearDinero(cierre.Diferencia));
            AddHeaderValue(header, 8, "Desde", FormatearFecha(snapshot.SelectToken("resumen.periodo.desde")));
            AddHeaderValue(header, 9, "Hasta", FormatearFecha(snapshot.SelectToken("resumen.periodo.hasta")));

            valores.Dock = DockStyle.Fill;
            valores.ReadOnly = true;
            valores.AllowUserToAddRows = false;
            valores.AllowUserToDeleteRows = false;
            valores.AutoGenerateColumns = false;
            valores.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            valores.RowHeadersVisible = false;
            valores.BackgroundColor = Color.White;
            valores.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            valores.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            valores.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(CierreValor.Campo),
                HeaderText = "Dato del cierre",
                FillWeight = 55,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            valores.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(CierreValor.Valor),
                HeaderText = "Valor guardado",
                FillWeight = 45,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            valores.DataSource = filas;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var reportTab = new TabPage("Resumen del cierre");
            var snapshotTab = new TabPage("Datos archivados");
            tabs.TabPages.Add(reportTab);
            tabs.TabPages.Add(snapshotTab);
            CrearVistaReporte(reportTab);
            snapshotTab.Controls.Add(valores);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };
            var close = new Button { Text = "Cerrar", Width = 100, Height = 32 };
            var print = new Button { Text = "Imprimir en 60 mm", Width = 150, Height = 32 };
            close.Click += (_, __) => Close();
            print.Click += (_, __) => Imprimir();
            actions.Controls.Add(close);
            actions.Controls.Add(print);

            Controls.Add(tabs);
            Controls.Add(actions);
            Controls.Add(header);
        }

        private void CrearVistaReporte(TabPage page)
        {
            var contenido = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(245, 247, 250)
            };
            page.Controls.Add(contenido);

            var secciones = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(2)
            };
            contenido.Controls.Add(secciones);

            if (reporteAutolavado == null)
            {
                secciones.Controls.Add(new Label
                {
                    Text = "Este snapshot no guardó producción ni comisiones por operario. "
                        + "Los totales siguientes provienen únicamente de los valores archivados; "
                        + "no se consultan datos actuales.",
                    AutoSize = true,
                    MaximumSize = new Size(720, 0),
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    ForeColor = Color.FromArgb(90, 90, 90),
                    Padding = new Padding(8)
                });
                secciones.Controls.Add(CrearTotalesArchivados());
                secciones.Controls.Add(CrearSeccion("Pagos por medio", CrearGrillaPagos(), 190));
                return;
            }

            secciones.Controls.Add(CrearTotalesReporte());
            secciones.Controls.Add(CrearSeccion("Pagos por medio", CrearGrillaPagos(), 190));
            secciones.Controls.Add(CrearSeccion("Producción y comisión por operario", CrearGrillaOperarios(), 260));
        }

        private Control CrearTotalesArchivados()
        {
            var tarjetas = new FlowLayoutPanel
            {
                AutoSize = true,
                MaximumSize = new Size(850, 0),
                WrapContents = true,
                Padding = new Padding(0, 0, 0, 8)
            };
            AgregarTarjeta(tarjetas, "Apertura", FormatearDinero(ValorArchivado("resumen.apertura")));
            AgregarTarjeta(tarjetas, "Subtotal pagos", FormatearTotal(TotalPagosArchivados()));
            AgregarTarjeta(tarjetas, "Crédito pendiente", FormatearDinero(ValorArchivado("resumen.creditoPendiente")));
            AgregarTarjeta(tarjetas, "Gastos", TotalArchivado(snapshot.SelectToken("resumen.gastosPorMedio")));
            AgregarTarjeta(tarjetas, "Vales", TotalArchivado(snapshot.SelectToken("resumen.valesPorMedio")));
            AgregarTarjeta(tarjetas, "Propinas por QR", FormatearDinero(ValorArchivado("resumen.propinasTransferencia")));
            AgregarTarjeta(tarjetas, "Efectivo esperado", FormatearDinero(ValorArchivado("resumen.efectivoEsperado")));
            return tarjetas;
        }

        private string ValorArchivado(string ruta) =>
            snapshot.SelectToken(ruta)?.ToString() ?? "No archivado";

        private static string TotalArchivado(JToken? token)
        {
            return FormatearTotal(SumarImportes(token));
        }

        private decimal? TotalPagosArchivados()
        {
            var payments = ObtenerPagosArchivados();
            var paymentTotal = SumarImportes(payments);
            var credit = ObtenerImporte(snapshot.SelectToken("resumen.creditoPendiente"));
            if (!paymentTotal.HasValue || !credit.HasValue) return null;
            try { return checked(paymentTotal.Value + credit.Value); }
            catch (OverflowException) { return null; }
        }

        private JArray? ObtenerPagosArchivados() =>
            reporteAutolavado?["pagosPorMedio"] as JArray
                ?? snapshot.SelectToken("resumen.cobrosPorMedio") as JArray;

        private static decimal? SumarImportes(JToken? token)
        {
            if (!(token is JArray filas)) return null;
            decimal total = 0m;
            try
            {
                foreach (var fila in filas.OfType<JObject>())
                {
                    var importe = ObtenerImporte(fila["importe"]);
                    if (!importe.HasValue) return null;
                    total = checked(total + importe.Value);
                }
                return total;
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        private static decimal? ObtenerImporte(JToken? token)
        {
            return decimal.TryParse(token?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                ? amount
                : null;
        }

        private static string FormatearTotal(decimal? amount) =>
            amount.HasValue ? amount.Value.ToString("C2", Cultura) : "No verificable";

        private Control CrearTotalesReporte()
        {
            var tarjetas = new FlowLayoutPanel
            {
                AutoSize = true,
                MaximumSize = new Size(850, 0),
                WrapContents = true,
                Padding = new Padding(0, 0, 0, 8)
            };
            AgregarTarjeta(tarjetas, "Producido total", DineroReporte("producidoTotal"));
            AgregarTarjeta(tarjetas, "Comisiones", DineroReporte("comisionesTotal"));
            AgregarTarjeta(tarjetas, "Subtotal pagos", FormatearTotal(TotalPagosArchivados()));
            AgregarTarjeta(tarjetas, "Gastos", DineroReporte("gastosTotal"));
            AgregarTarjeta(tarjetas, "Vales", DineroReporte("valesTotal"));
            AgregarTarjeta(tarjetas, "Servicios finalizados", TextoReporte("serviciosFinalizados"));
            return tarjetas;
        }

        private DataGridView CrearGrillaPagos()
        {
            var grid = CrearGrilla("Medio", "Categoría", "Importe");
            var pagos = ObtenerPagosArchivados();
            if (pagos != null)
            {
                foreach (var pago in pagos.OfType<JObject>())
                    grid.Rows.Add(pago["nombre"]?.ToString() ?? "Desconocido",
                        pago["categoria"]?.ToString() ?? "Desconocida",
                        FormatearDinero(pago["importe"]?.ToString()));
            }
            else
                grid.Rows.Add("Pagos", "", "No archivado");

            var credito = snapshot.SelectToken("resumen.creditoPendiente");
            if (credito != null)
                grid.Rows.Add("Pagos Crédito", "CRÉDITO", FormatearDinero(credito.ToString()));
            return grid;
        }

        private DataGridView CrearGrillaOperarios()
        {
            var grid = CrearGrilla("Operario", "Producido", "Comisión", "Servicios");
            if (reporteAutolavado?["produccionOperarios"] is JArray operarios)
            {
                foreach (var operario in operarios.OfType<JObject>())
                    grid.Rows.Add(operario["nombre"]?.ToString() ?? "Desconocido",
                        FormatearDinero(operario["producido"]?.ToString()),
                        FormatearDinero(operario["comision"]?.ToString()),
                        operario["serviciosFinalizados"]?.ToString() ?? "0");
            }
            return grid;
        }

        private string TextoReporte(string campo) =>
            reporteAutolavado?[campo]?.ToString() ?? "Desconocido";

        private string DineroReporte(string campo) =>
            FormatearDinero(reporteAutolavado?[campo]?.ToString());

        private static DataGridView CrearGrilla(params string[] columnas)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                DefaultCellStyle = { WrapMode = DataGridViewTriState.True },
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            };
            foreach (var columna in columnas)
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = columna,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            return grid;
        }

        private static Control CrearSeccion(string titulo, Control contenido, int altura)
        {
            var grupo = new GroupBox
            {
                Text = titulo,
                Width = 830,
                Height = altura,
                Padding = new Padding(8),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            contenido.Dock = DockStyle.Fill;
            contenido.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            grupo.Controls.Add(contenido);
            return grupo;
        }

        private static void AgregarTarjeta(FlowLayoutPanel panel, string titulo, string valor)
        {
            var tarjeta = new Panel
            {
                Width = 155,
                Height = 74,
                Margin = new Padding(4),
                Padding = new Padding(8),
                BackColor = Color.White
            };
            var contenido = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            contenido.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenido.Controls.Add(new Label
            {
                Text = titulo,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(90, 90, 90),
                Font = new Font("Segoe UI", 8, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 0, 0);
            contenido.Controls.Add(new Label
            {
                Text = valor,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 0, 1);
            tarjeta.Controls.Add(contenido);
            panel.Controls.Add(tarjeta);
        }

        private static string FormatearFecha(JToken? token)
        {
            var value = token?.ToString();
            return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var date)
                ? date.ToLocalTime().ToString("g", Cultura)
                : value ?? "Desconocido";
        }

        private static void AddHeaderValue(TableLayoutPanel panel, int index, string label, string value)
        {
            var row = index / 2;
            var column = (index % 2) * 2;
            while (panel.RowCount <= row)
            {
                panel.RowCount++;
                panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            panel.Controls.Add(new Label
            {
                Text = label + ":",
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Padding = new Padding(2, 6, 2, 4)
            }, column, row);
            panel.Controls.Add(new Label
            {
                Text = value,
                AutoSize = true,
                MaximumSize = new Size(280, 0),
                Padding = new Padding(2, 6, 8, 4)
            }, column + 1, row);
        }

        private void Imprimir()
        {
            try
            {
                var text = CrearTextoImpresion();
                var logoBase64 = EmpresaController.Actual?.LogoBase64?.Trim();
                if (logoBase64 != null && logoBase64.Length == 0)
                    logoBase64 = null;
                using (var logoStream = logoBase64 == null ? null
                    : new System.IO.MemoryStream(Convert.FromBase64String(logoBase64)))
                using (var logo = logoStream == null ? null : Image.FromStream(logoStream))
                using (var document = new PrintDocument())
                using (var font = new Font("Consolas", 7.5f))
                {
                    var offset = 0;
                    document.DocumentName = $"Cierre caja {cierre.IdCaja} v{cierre.Version}";
                    document.DefaultPageSettings.PaperSize = new PaperSize("Rollo térmico 60 mm", 236,
                        CalcularAlturaPapel(text, logo != null));
                    document.DefaultPageSettings.Margins = new Margins(5, 5, 8, 8);
                    document.BeginPrint += (_, __) => offset = 0;
                    document.PrintPage += (_, args) =>
                    {
                        var remaining = text.Substring(offset);
                        var bounds = args.MarginBounds;
                        if (offset == 0 && logo != null)
                        {
                            var scale = Math.Min(Math.Min(200f, bounds.Width) / logo.Width,
                                Math.Min(110f, bounds.Height / 3f) / logo.Height);
                            var logoWidth = logo.Width * scale;
                            var logoHeight = logo.Height * scale;
                            args.Graphics.DrawImage(logo,
                                bounds.Left + (bounds.Width - logoWidth) / 2f, bounds.Top, logoWidth, logoHeight);
                            var used = (int)Math.Ceiling(logoHeight) + 8;
                            bounds = new Rectangle(bounds.Left, bounds.Top + used, bounds.Width, bounds.Height - used);
                        }
                        using (var format = new StringFormat(StringFormat.GenericTypographic))
                        {
                            int characters;
                            int lines;
                            args.Graphics.MeasureString(remaining, font, bounds.Size, format, out characters, out lines);
                            if (characters <= 0)
                                throw new InvalidOperationException("El papel configurado no tiene espacio para imprimir el detalle.");
                            args.Graphics.DrawString(remaining.Substring(0, characters), font, Brushes.Black,
                                bounds, format);
                            offset += characters;
                        }
                        args.HasMorePages = offset < text.Length;
                    };

                    using (var preview = new Form
                    {
                        Text = $"Vista preliminar - Cierre {cierre.IdCaja} v{cierre.Version}",
                        StartPosition = FormStartPosition.CenterParent,
                        MinimumSize = new Size(720, 520),
                        Size = new Size(900, 700)
                    })
                    {
                        var previewControl = new PrintPreviewControl
                        {
                            Dock = DockStyle.Fill,
                            Document = document,
                            AutoZoom = true,
                            UseAntiAlias = true
                        };
                        var zoomBar = new FlowLayoutPanel
                        {
                            Dock = DockStyle.Top,
                            Height = 44,
                            Padding = new Padding(8),
                            WrapContents = false
                        };
                        var zoomLabel = new Label
                        {
                            Text = "Zoom:",
                            AutoSize = true,
                            Padding = new Padding(0, 6, 4, 0)
                        };
                        var zoomSelector = new ComboBox
                        {
                            DropDownStyle = ComboBoxStyle.DropDownList,
                            Width = 100
                        };
                        zoomSelector.Items.AddRange(new object[]
                        {
                            "Ajustar", "50%", "75%", "100%", "125%", "150%", "200%", "300%"
                        });
                        var zoomLevels = new[] { 0.5d, 0.75d, 1d, 1.25d, 1.5d, 2d, 3d };
                        zoomSelector.SelectedIndexChanged += (_, __) =>
                        {
                            previewControl.AutoZoom = zoomSelector.SelectedIndex == 0;
                            if (zoomSelector.SelectedIndex > 0)
                                previewControl.Zoom = zoomLevels[zoomSelector.SelectedIndex - 1];
                            previewControl.Invalidate();
                        };
                        zoomSelector.SelectedIndex = 0;
                        zoomBar.Controls.Add(zoomLabel);
                        zoomBar.Controls.Add(zoomSelector);
                        var actions = new FlowLayoutPanel
                        {
                            Dock = DockStyle.Bottom,
                            Height = 52,
                            FlowDirection = FlowDirection.RightToLeft,
                            Padding = new Padding(8)
                        };
                        var closePreview = new Button { Text = "Cerrar", Width = 100, Height = 32 };
                        var print = new Button { Text = "Imprimir", Width = 110, Height = 32 };
                        closePreview.Click += (_, __) => preview.Close();
                        print.Click += (_, __) =>
                        {
                            try
                            {
                                using (var dialog = new PrintDialog
                                {
                                    Document = document,
                                    UseEXDialog = true,
                                    AllowSomePages = false
                                })
                                {
                                    if (dialog.ShowDialog(preview) != DialogResult.OK) return;
                                    document.Print();
                                    preview.DialogResult = DialogResult.OK;
                                    preview.Close();
                                }
                            }
                            catch (Exception error)
                            {
                                MessageBox.Show(preview, error.Message, "No se pudo imprimir el cierre",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        };
                        actions.Controls.Add(closePreview);
                        actions.Controls.Add(print);
                        preview.Controls.Add(previewControl);
                        preview.Controls.Add(actions);
                        preview.Controls.Add(zoomBar);
                        preview.ShowDialog(this);
                    }
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "No se pudo imprimir el cierre",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static int CalcularAlturaPapel(string text, bool incluirLogo)
        {
            const int caracteresPorLinea = 30;
            const int centesimasDePulgadaPorLinea = 14;
            var lineas = 0;
            foreach (var linea in text.Split('\n'))
            {
                var caracteres = linea.TrimEnd('\r').Length;
                lineas += Math.Max(1, (caracteres + caracteresPorLinea - 1) / caracteresPorLinea);
            }
            var altoLogo = incluirLogo ? 120 : 0;
            return Math.Max(160, Math.Min(1100, 16 + altoLogo + lineas * centesimasDePulgadaPorLinea));
        }

        private string CrearTextoImpresion()
        {
            var company = EmpresaController.Actual;
            var text = new StringBuilder();
            if (company != null)
            {
                if (!string.IsNullOrWhiteSpace(company.NombreComercial))
                    text.AppendLine(Centrar(company.NombreComercial, 32));
                if (!string.IsNullOrWhiteSpace(company.Telefono))
                    text.AppendLine(Centrar("CELULAR: " + company.Telefono, 32));
                if (!string.IsNullOrWhiteSpace(company.Correo))
                    text.AppendLine(Centrar(company.Correo, 32));
                text.AppendLine();
            }

            text.AppendLine(Centrar("CIERRE DE CAJA No " + cierre.IdCaja.ToString(Cultura), 32))
                .AppendLine("Fecha desde: " + FormatearFecha(snapshot.SelectToken("resumen.periodo.desde")))
                .AppendLine("Fecha hasta: " + FormatearFecha(snapshot.SelectToken("resumen.periodo.hasta")))
                .AppendLine("Servicios Finalizados: " + (reporteAutolavado == null
                    ? "No archivado" : TextoReporte("serviciosFinalizados")));

            var pagos = ObtenerPagosArchivados();
            if (pagos != null)
                foreach (var pago in pagos.OfType<JObject>())
                    text.AppendLine("Pagos " + (pago["nombre"]?.ToString() ?? "Desconocido") + ": "
                        + FormatearDinero(pago["importe"]?.ToString()));
            else
                text.AppendLine("Pagos por medio: No archivados");

            var credito = ObtenerImporte(snapshot.SelectToken("resumen.creditoPendiente"));
            if (credito.HasValue)
                text.AppendLine("Pagos Crédito: " + credito.Value.ToString("C2", Cultura));
            else
                text.AppendLine("Pagos Crédito: No archivado");

            var subtotal = TotalPagosArchivados();
            var gastos = TotalGastosArchivados();
            var vales = TotalValesArchivados();
            text.AppendLine("SUBTOTAL: " + FormatearTotal(subtotal))
                .AppendLine()
                .AppendLine("Gastos: " + FormatearTotal(gastos))
                .AppendLine("Vales: " + FormatearTotal(vales))
                .AppendLine()
                .AppendLine(Centrar("TOTAL CAJA:", 32))
                .AppendLine(Centrar(FormatearTotal(CalcularTotalCaja(subtotal, gastos, vales)), 32))
                .AppendLine()
                .AppendLine(Centrar("Software: CarWash", 32));
            return text.ToString();
        }

        private decimal? TotalGastosArchivados() =>
            reporteAutolavado == null
                ? SumarImportes(snapshot.SelectToken("resumen.gastosPorMedio"))
                : ObtenerImporte(reporteAutolavado["gastosTotal"]);

        private decimal? TotalValesArchivados() =>
            reporteAutolavado == null
                ? SumarImportes(snapshot.SelectToken("resumen.valesPorMedio"))
                : ObtenerImporte(reporteAutolavado["valesTotal"]);

        private static decimal? CalcularTotalCaja(decimal? subtotal, decimal? gastos, decimal? vales)
        {
            if (!subtotal.HasValue || !gastos.HasValue || !vales.HasValue) return null;
            try { return checked(subtotal.Value - gastos.Value - vales.Value); }
            catch (OverflowException) { return null; }
        }

        private static string Centrar(string value, int width) =>
            value.Length >= width ? value : new string(' ', (width - value.Length) / 2) + value;

        private static List<CierreValor> Aplanar(JToken token)
        {
            var values = new List<CierreValor>();
            AgregarValores(token, "", values);
            return values;
        }

        private static void AgregarValores(JToken token, string ruta, List<CierreValor> values)
        {
            if (token is JObject obj)
            {
                foreach (var property in obj.Properties())
                {
                    var label = Etiquetas.TryGetValue(property.Name, out var translated)
                        ? translated
                        : Regex.Replace(property.Name, "([a-z0-9])([A-Z])", "$1 $2");
                    AgregarValores(property.Value, UnirRuta(ruta, label), values);
                }
                return;
            }

            if (token is JArray array)
            {
                if (array.Count == 0)
                {
                    values.Add(new CierreValor { Campo = ruta, Valor = "Sin registros" });
                    return;
                }
                for (var index = 0; index < array.Count; index++)
                    AgregarValores(array[index], UnirRuta(ruta, "Elemento " + (index + 1).ToString(Cultura)), values);
                return;
            }

            var raw = token.Type == JTokenType.Null ? "Desconocido" : token.ToString(Formatting.None);
            values.Add(new CierreValor { Campo = ruta, Valor = FormatearValor(raw, ruta) });
        }

        private static string UnirRuta(string parent, string child) =>
            string.IsNullOrWhiteSpace(parent) ? child : parent + " > " + child;

        private static string FormatearValor(string value, string ruta)
        {
            var name = ruta.Split('>').Last().Trim();
            if (name.IndexOf("fecha", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("confirmado", StringComparison.OrdinalIgnoreCase) >= 0
                || name.Equals("Desde", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Hasta", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var date))
                    return date.ToLocalTime().ToString("g", Cultura);
                if (DateTime.TryParse(value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var localDate))
                    return localDate.ToLocalTime().ToString("g", Cultura);
            }

            if (EsCampoMonetario(name) && decimal.TryParse(value, NumberStyles.Number,
                CultureInfo.InvariantCulture, out var amount))
                return amount.ToString("C2", Cultura);

            if (bool.TryParse(value, out var boolean))
                return boolean ? "Sí" : "No";
            return value;
        }

        private static string FormatearDinero(string? value)
        {
            if (value == null) return "Desconocido";
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                ? amount.ToString("C2", Cultura)
                : value;
        }

        private static bool EsCampoMonetario(string name)
        {
            return name.IndexOf("importe", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("efectivo", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("apertura", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("diferencia", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("credito", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("ingresos", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("egresos", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("vales", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("propina", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("total", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("precio", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private sealed class CierreValor
        {
            public string Campo { get; set; } = "";
            public string Valor { get; set; } = "";
        }
    }
}
