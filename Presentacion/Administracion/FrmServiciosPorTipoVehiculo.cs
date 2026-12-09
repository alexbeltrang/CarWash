using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Utilidades;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmServiciosPorTipoVehiculo : FormularioConTema
    {
        private readonly ServiciosController controller = new ServiciosController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly ListBox servicios = new ListBox();
        private readonly TextBox nombre = new TextBox();
        private readonly CheckBox activo = new CheckBox();
        private readonly ComboBox tipoVehiculo = new ComboBox();
        private readonly CheckBox aplicaTipo = new CheckBox();
        private readonly NumericUpDown precio = new NumericUpDown();
        private readonly NumericUpDown precioBaseComision = new NumericUpDown();
        private readonly Button nuevo = new Button();
        private readonly Button guardar = new Button();
        private readonly Button recargar = new Button();
        private readonly Button cerrar = new Button();
        private readonly Label estado = new Label();
        private ServicioAdministracionCatalogoDTO? catalogo;
        private int? servicioSeleccionado;
        private int? tipoSeleccionado;
        private bool actualizando;
        private bool cambiosPendientes;
        private bool ocupado;

        public FrmServiciosPorTipoVehiculo()
        {
            Text = "Servicios por tipo de vehículo";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new System.Drawing.Size(850, 560);
            Size = new System.Drawing.Size(1100, 700);
            ConstruirInterfaz();

            servicios.SelectedIndexChanged += Servicios_SelectedIndexChanged;
            tipoVehiculo.SelectedIndexChanged += TipoVehiculo_SelectedIndexChanged;
            nombre.TextChanged += (_, __) => MarcarCambio();
            activo.CheckedChanged += (_, __) => MarcarCambio();
            aplicaTipo.CheckedChanged += (_, __) =>
            {
                ActualizarEstadoTarifa();
                MarcarCambio();
            };
            precio.ValueChanged += (_, __) => MarcarCambio();
            precioBaseComision.ValueChanged += (_, __) => MarcarCambio();
            nuevo.Click += (_, __) => CrearNuevo();
            guardar.Click += async (_, __) => await GuardarAsync();
            recargar.Click += async (_, __) =>
            {
                if (ConfirmarDescartar()) await CargarAsync(servicioSeleccionado, tipoSeleccionado);
            };
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => await CargarAsync(null, null);
            FormClosing += (_, args) =>
            {
                if (cambiosPendientes && !ConfirmarDescartar())
                    args.Cancel = true;
            };
            FormClosed += (_, __) =>
            {
                lifetime.Cancel();
                lifetime.Dispose();
            };
            EstablecerOcupado(false);
        }

        private void ConstruirInterfaz()
        {
            var contenedor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 4
            };
            contenedor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            contenedor.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            contenedor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenedor.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

            var titulo = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Registro y administración de servicios",
                Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            contenedor.Controls.Add(titulo, 0, 0);

            var filtroTipo = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0)
            };
            filtroTipo.Controls.Add(new Label
            {
                Text = "Tipo de vehículo:",
                AutoSize = true,
                Padding = new Padding(0, 7, 8, 0)
            });
            tipoVehiculo.DropDownStyle = ComboBoxStyle.DropDownList;
            tipoVehiculo.Width = 300;
            filtroTipo.Controls.Add(tipoVehiculo);
            contenedor.Controls.Add(filtroTipo, 0, 1);

            var panelPrincipal = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1
            };
            var panelListado = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            panelListado.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panelListado.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panelListado.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            panelListado.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Servicios",
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 0);
            servicios.Dock = DockStyle.Fill;
            servicios.DisplayMember = "Texto";
            panelListado.Controls.Add(servicios, 0, 1);
            nuevo.Text = "Nuevo servicio";
            nuevo.Dock = DockStyle.Fill;
            panelListado.Controls.Add(nuevo, 0, 2);
            panelPrincipal.Panel1.Controls.Add(panelListado);

            var editor = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 0, 0), ColumnCount = 1, RowCount = 4 };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

            var nombrePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            nombrePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            nombrePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            nombrePanel.Controls.Add(new Label
            {
                Text = "Nombre del servicio",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 0);
            nombre.Dock = DockStyle.Fill;
            nombrePanel.Controls.Add(nombre, 1, 0);
            editor.Controls.Add(nombrePanel, 0, 0);

            activo.Text = "Servicio activo";
            activo.Dock = DockStyle.Fill;
            editor.Controls.Add(activo, 0, 1);

            var grupoPrecio = new GroupBox
            {
                Text = "Tarifa para el tipo de vehículo seleccionado",
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };
            var camposPrecio = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 3,
                Height = 120
            };
            camposPrecio.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205));
            camposPrecio.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            camposPrecio.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            camposPrecio.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            camposPrecio.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            aplicaTipo.Text = "Configurar tarifa";
            aplicaTipo.Dock = DockStyle.Fill;
            camposPrecio.Controls.Add(aplicaTipo, 0, 0);
            camposPrecio.SetColumnSpan(aplicaTipo, 2);
            camposPrecio.Controls.Add(new Label
            {
                Text = "Precio",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 1);
            ConfigurarCampoMonetario(precio);
            camposPrecio.Controls.Add(precio, 1, 1);
            camposPrecio.Controls.Add(new Label
            {
                Text = "Precio base comisión",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 2);
            ConfigurarCampoMonetario(precioBaseComision);
            camposPrecio.Controls.Add(precioBaseComision, 1, 2);
            grupoPrecio.Controls.Add(camposPrecio);
            editor.Controls.Add(grupoPrecio, 0, 2);

            var ayuda = new Label
            {
                Dock = DockStyle.Fill,
                Text = "La lista muestra todos los servicios; “Sin tarifa” indica que aún no está configurado para este tipo.",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            editor.Controls.Add(ayuda, 0, 3);
            panelPrincipal.Panel2.Controls.Add(editor);
            contenedor.Controls.Add(panelPrincipal, 0, 2);

            var pie = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pie.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pie.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            estado.Dock = DockStyle.Fill;
            estado.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            pie.Controls.Add(estado, 0, 0);
            var acciones = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            cerrar.Text = "Cerrar";
            recargar.Text = "Recargar";
            guardar.Text = "Guardar";
            acciones.Controls.Add(cerrar);
            acciones.Controls.Add(recargar);
            acciones.Controls.Add(guardar);
            pie.Controls.Add(acciones, 1, 0);
            contenedor.Controls.Add(pie, 0, 3);
            Controls.Add(contenedor);

            Shown += (_, __) =>
            {
                panelPrincipal.Panel1MinSize = 220;
                var panel2MinSizeObjetivo = 450;
                var panel2MinSizeMaximo = Math.Max(0, panelPrincipal.Width - panelPrincipal.Panel1MinSize);
                panelPrincipal.Panel2MinSize = Math.Min(panel2MinSizeObjetivo, panel2MinSizeMaximo);

                var distanciaMaxima = panelPrincipal.Width - panelPrincipal.Panel2MinSize;
                panelPrincipal.SplitterDistance = distanciaMaxima >= panelPrincipal.Panel1MinSize
                    ? Math.Min(300, distanciaMaxima)
                    : panelPrincipal.Panel1MinSize;
            };
        }

        private static void ConfigurarCampoMonetario(NumericUpDown campo)
        {
            campo.Dock = DockStyle.Fill;
            campo.DecimalPlaces = 2;
            campo.Maximum = decimal.MaxValue;
            campo.Minimum = 0;
            campo.ThousandsSeparator = true;
        }

        private async Task CargarAsync(int? seleccionarId, int? seleccionarTipoId)
        {
            if (!clsConnection.EsAdministrador)
            {
                estado.Text = "Solo administradores pueden administrar servicios.";
                EstablecerOcupado(true);
                return;
            }

            EstablecerOcupado(true);
            catalogo = null;
            estado.Text = "Cargando tipos de vehículo...";
            try
            {
                var tipos = await controller.ObtenerTiposAdministracionAsync(lifetime.Token);
                var tiposActivos = tipos.Where(tipo => !tipo.IsDelete)
                    .OrderBy(tipo => tipo.Nombre).ToList();
                ActualizarTiposVehiculo(tiposActivos, seleccionarTipoId);

                if (tiposActivos.Count == 0)
                {
                    ActualizarListado(null);
                    estado.Text = "No hay tipos de vehículo activos registrados.";
                    return;
                }

                estado.Text = "Cargando servicios y tarifas...";
                catalogo = await controller.ObtenerAdministracionAsync(lifetime.Token);
                catalogo.TiposVehiculo = tipos;
                ActualizarListado(seleccionarId);
                estado.Text = catalogo.Servicios.Count == 0
                    ? "No hay servicios registrados."
                    : "";
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                estado.Text = error.Message;
                MessageBox.Show(this, error.Message, "Carga de servicios",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { if (!IsDisposed) EstablecerOcupado(false); }
        }

        private void ActualizarTiposVehiculo(
            System.Collections.Generic.List<TipoVehiculoAdministracionDTO> tipos,
            int? seleccionarId)
        {
            actualizando = true;
            try
            {
                tipoVehiculo.DataSource = null;
                tipoVehiculo.DisplayMember = "Nombre";
                tipoVehiculo.ValueMember = "IdTipoVehiculo";
                tipoVehiculo.DataSource = tipos;
                tipoVehiculo.SelectedItem = tipos.FirstOrDefault(tipo => tipo.IdTipoVehiculo == seleccionarId)
                    ?? tipos.FirstOrDefault();
                tipoSeleccionado = (tipoVehiculo.SelectedItem as TipoVehiculoAdministracionDTO)?.IdTipoVehiculo;
            }
            finally { actualizando = false; }
        }

        private void ActualizarListado(int? seleccionarId)
        {
            actualizando = true;
            try
            {
                var elementos = catalogo?.Servicios
                    .OrderBy(servicio => servicio.Nombre)
                    .Select(servicio => new ServicioListaItem(servicio.IdServicio,
                        CrearTextoServicio(servicio)))
                    .ToList() ?? new System.Collections.Generic.List<ServicioListaItem>();
                servicios.DataSource = null;
                servicios.DisplayMember = "Texto";
                servicios.DataSource = elementos;
                servicios.SelectedItem = elementos.FirstOrDefault(elemento => elemento.Id == seleccionarId);
            }
            finally { actualizando = false; }

            var seleccionado = servicios.SelectedItem as ServicioListaItem;
            CargarServicio(seleccionado == null
                ? null
                : catalogo?.Servicios.FirstOrDefault(servicio => servicio.IdServicio == seleccionado.Id));
        }

        private string CrearTextoServicio(ServicioAdministracionDTO servicio)
        {
            var tarifa = servicio.Precios.FirstOrDefault(precio => precio.IdTipoVehiculo == tipoSeleccionado);
            var detalleTarifa = tarifa == null
                ? "Sin tarifa"
                : tarifa.Precio.ToString("C", CultureInfo.CurrentCulture);
            return servicio.Nombre
                + (servicio.IsDelete ? " (Inactivo)" : "")
                + " — " + detalleTarifa;
        }

        private void Servicios_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (actualizando) return;
            if (!ConfirmarDescartar())
            {
                ActualizarListado(servicioSeleccionado);
                return;
            }

            var seleccionado = servicios.SelectedItem as ServicioListaItem;
            CargarServicio(seleccionado == null
                ? null
                : catalogo?.Servicios.FirstOrDefault(servicio => servicio.IdServicio == seleccionado.Id));
        }

        private void TipoVehiculo_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (actualizando) return;
            var nuevoTipo = (tipoVehiculo.SelectedItem as TipoVehiculoAdministracionDTO)?.IdTipoVehiculo;
            if (!nuevoTipo.HasValue || nuevoTipo == tipoSeleccionado) return;
            if (!ConfirmarDescartar())
            {
                actualizando = true;
                try
                {
                    tipoVehiculo.SelectedValue = tipoSeleccionado;
                }
                finally { actualizando = false; }
                return;
            }

            tipoSeleccionado = nuevoTipo;
            ActualizarListado(servicioSeleccionado);
        }

        private void CargarServicio(ServicioAdministracionDTO? servicio)
        {
            actualizando = true;
            try
            {
                servicioSeleccionado = servicio?.IdServicio;
                nombre.Text = servicio?.Nombre ?? "";
                activo.Checked = servicio == null || !servicio.IsDelete;
                var tarifa = servicio?.Precios.FirstOrDefault(precio =>
                    precio.IdTipoVehiculo == tipoSeleccionado);
                aplicaTipo.Checked = tarifa != null;
                precio.Value = tarifa?.Precio ?? 0m;
                precioBaseComision.Value = tarifa?.PrecioBaseComision ?? 0m;
                ActualizarEstadoTarifa();
                cambiosPendientes = false;
                estado.Text = "";
            }
            finally { actualizando = false; }
        }

        private void ActualizarEstadoTarifa()
        {
            precio.Enabled = aplicaTipo.Checked;
            precioBaseComision.Enabled = aplicaTipo.Checked;
        }

        private void CrearNuevo()
        {
            if (!ConfirmarDescartar()) return;
            LimpiarEditor();
            estado.Text = "Ingrese el nombre del servicio y configure su tarifa para el tipo seleccionado.";
            nombre.Focus();
        }

        private void LimpiarEditor()
        {
            actualizando = true;
            try
            {
                servicios.ClearSelected();
                servicioSeleccionado = null;
                nombre.Clear();
                activo.Checked = true;
                aplicaTipo.Checked = false;
                precio.Value = 0;
                precioBaseComision.Value = 0;
                cambiosPendientes = false;
                ActualizarEstadoTarifa();
            }
            finally { actualizando = false; }
        }

        private async Task GuardarAsync()
        {
            if (!clsConnection.EsAdministrador || catalogo == null || !tipoSeleccionado.HasValue) return;
            var nombreServicio = nombre.Text.Trim();
            if (nombreServicio.Length == 0)
            {
                estado.Text = "El nombre del servicio es obligatorio.";
                nombre.Focus();
                return;
            }

            var tarifas = new System.Collections.Generic.List<PrecioServicioVehiculoRequestDTO>();
            if (servicioSeleccionado.HasValue)
            {
                var servicioActual = catalogo.Servicios.FirstOrDefault(
                    servicio => servicio.IdServicio == servicioSeleccionado.Value);
                if (servicioActual != null)
                {
                    tarifas.AddRange(servicioActual.Precios
                        .Where(tarifa => tarifa.IdTipoVehiculo != tipoSeleccionado.Value)
                        .Select(tarifa => new PrecioServicioVehiculoRequestDTO
                        {
                            IdTipoVehiculo = tarifa.IdTipoVehiculo,
                            Precio = tarifa.Precio,
                            PrecioBaseComision = tarifa.PrecioBaseComision
                        }));
                }
            }

            if (aplicaTipo.Checked)
            {
                tarifas.Add(new PrecioServicioVehiculoRequestDTO
                {
                    IdTipoVehiculo = tipoSeleccionado.Value,
                    Precio = precio.Value,
                    PrecioBaseComision = precioBaseComision.Value
                });
            }

            EstablecerOcupado(true);
            estado.Text = "Guardando servicio...";
            var tipoIdGuardado = tipoSeleccionado.Value;
            try
            {
                await controller.GuardarAdministracionAsync(
                    servicioSeleccionado,
                    new GuardarServicioAdministracionDTO
                    {
                        Nombre = nombreServicio,
                        IsDelete = !activo.Checked,
                        Precios = tarifas
                    },
                    lifetime.Token);

                await CargarAsync(null, tipoIdGuardado);
                if (!IsDisposed)
                {
                    LimpiarEditor();
                    estado.Text = catalogo == null
                        ? "Servicio guardado, pero no se pudo actualizar la lista. Pulse Actualizar lista para reintentar."
                        : "Servicio guardado.";
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { estado.Text = error.Message; }
            finally { if (!IsDisposed) EstablecerOcupado(false); }
        }

        private bool ConfirmarDescartar() =>
            !cambiosPendientes || MessageBox.Show(this,
                "Hay cambios sin guardar. ¿Desea descartarlos?",
                "Servicios por tipo de vehículo",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;

        private void MarcarCambio()
        {
            if (actualizando) return;
            cambiosPendientes = true;
            estado.Text = "Cambios pendientes de guardar.";
        }

        private void EstablecerOcupado(bool valor)
        {
            ocupado = valor;
            var habilitado = !ocupado && clsConnection.EsAdministrador;
            var tiposCargados = tipoVehiculo.Items.Count > 0;
            var datosCargados = catalogo != null && tipoSeleccionado.HasValue;
            servicios.Enabled = habilitado && datosCargados;
            nombre.Enabled = habilitado && datosCargados;
            activo.Enabled = habilitado && datosCargados;
            tipoVehiculo.Enabled = habilitado && tiposCargados;
            aplicaTipo.Enabled = habilitado && datosCargados;
            precio.Enabled = habilitado && datosCargados && aplicaTipo.Checked;
            precioBaseComision.Enabled = habilitado && datosCargados && aplicaTipo.Checked;
            nuevo.Enabled = habilitado && datosCargados;
            recargar.Enabled = habilitado;
            guardar.Enabled = habilitado && datosCargados;
        }

        private sealed class ServicioListaItem
        {
            public ServicioListaItem(int id, string texto) { Id = id; Texto = texto; }
            public int Id { get; }
            public string Texto { get; }
        }
    }
}
