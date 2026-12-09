using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Utilidades;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmAdministracionOperarios : FormularioConTema
    {
        private readonly OperarioAdministracionController controller = new OperarioAdministracionController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly ListBox listaOperarios = new ListBox();
        private readonly TextBox nombres = new TextBox();
        private readonly TextBox apellidos = new TextBox();
        private readonly TextBox email = new TextBox();
        private readonly TextBox celular = new TextBox();
        private readonly CheckBox activo = new CheckBox();
        private readonly DataGridView tablaComisiones = new DataGridView();
        private readonly Button nuevo = new Button();
        private readonly Button recargar = new Button();
        private readonly Button guardar = new Button();
        private readonly Button cerrar = new Button();
        private readonly Label estado = new Label();
        private bool setting;
        private bool dirty;
        private bool loaded;
        private bool newOperator;
        private bool busy;
        private int? selectedOperatorId;

        public FrmAdministracionOperarios()
        {
            Text = "Administración de operarios";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(1000, 680);
            Size = new Size(1200, 780);
            ConstruirInterfaz();

            listaOperarios.SelectedIndexChanged += ListaOperarios_SelectedIndexChanged;
            nombres.TextChanged += (_, __) => MarcarCambio();
            apellidos.TextChanged += (_, __) => MarcarCambio();
            email.TextChanged += (_, __) => MarcarCambio();
            celular.TextChanged += (_, __) => MarcarCambio();
            activo.CheckedChanged += (_, __) => MarcarCambio();
            tablaComisiones.CellValueChanged += (_, __) => MarcarCambio();
            tablaComisiones.RowsRemoved += (_, __) => MarcarCambio();
            tablaComisiones.CurrentCellDirtyStateChanged += (_, __) =>
            {
                if (tablaComisiones.IsCurrentCellDirty)
                    tablaComisiones.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            nuevo.Click += (_, __) => CrearNuevo();
            recargar.Click += async (_, __) =>
            {
                if ((!dirty && !newOperator) || ConfirmarDescartar())
                    await CargarAsync(selectedOperatorId);
            };
            guardar.Click += async (_, __) => await GuardarAsync();
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => { await CargarAsync(null); };
            FormClosing += (_, args) =>
            {
                if ((dirty || newOperator) && !ConfirmarDescartar())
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
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 4
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            root.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Registro y administración de operarios",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 3, 0, 0)
            };
            nuevo.Text = "Nuevo operario";
            recargar.Text = "Actualizar lista";
            nuevo.Width = 140;
            recargar.Width = 140;
            toolbar.Controls.Add(nuevo);
            toolbar.Controls.Add(recargar);
            root.Controls.Add(toolbar, 0, 1);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1,
                SplitterDistance = 300,
                Panel1MinSize = 230
            };
            var listPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            listPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listPanel.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Operarios",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            listaOperarios.Dock = DockStyle.Fill;
            listaOperarios.DisplayMember = "Texto";
            listPanel.Controls.Add(listaOperarios, 0, 1);
            split.Panel1.Controls.Add(listPanel);

            var editor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 0, 0, 0),
                ColumnCount = 1,
                RowCount = 3
            };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 196));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var index = 0; index < 5; index++)
                fields.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
            AgregarCampo(fields, "Nombres:", nombres, 0);
            AgregarCampo(fields, "Apellidos:", apellidos, 1);
            AgregarCampo(fields, "Correo:", email, 2);
            AgregarCampo(fields, "Celular:", celular, 3);
            activo.Text = "Operario activo";
            activo.Dock = DockStyle.Fill;
            fields.Controls.Add(activo, 1, 4);
            editor.Controls.Add(fields, 0, 0);

            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Comisiones: una tarifa para cada día de la semana",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 1);

            ConfigurarTablaComisiones();
            editor.Controls.Add(tablaComisiones, 0, 2);
            split.Panel2.Controls.Add(editor);
            root.Controls.Add(split, 0, 2);

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            estado.Dock = DockStyle.Fill;
            estado.TextAlign = ContentAlignment.MiddleLeft;
            estado.AutoEllipsis = true;
            footer.Controls.Add(estado, 0, 0);
            var actions = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            guardar.Text = "Guardar";
            cerrar.Text = "Cerrar";
            guardar.Width = 110;
            cerrar.Width = 100;
            guardar.Margin = new Padding(3, 0, 3, 0);
            cerrar.Margin = new Padding(3, 0, 3, 0);
            actions.Controls.Add(cerrar);
            actions.Controls.Add(guardar);
            footer.Controls.Add(actions, 1, 0);
            root.Controls.Add(footer, 0, 3);
            Controls.Add(root);

            Shown += (_, __) =>
            {
                const int panel2MinSizeObjetivo = 600;
                var panel2MinSizeMaximo = Math.Max(0, split.Width - split.Panel1MinSize);
                split.Panel2MinSize = Math.Min(panel2MinSizeObjetivo, panel2MinSizeMaximo);

                var splitterMaximo = split.Width - split.Panel2MinSize;
                if (split.SplitterDistance > splitterMaximo)
                    split.SplitterDistance = splitterMaximo;
            };
        }

        private static void AgregarCampo(TableLayoutPanel tabla, string texto, Control control, int fila)
        {
            tabla.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = texto,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, fila);
            control.Dock = DockStyle.Fill;
            tabla.Controls.Add(control, 1, fila);
        }

        private void ConfigurarTablaComisiones()
        {
            tablaComisiones.Dock = DockStyle.Fill;
            tablaComisiones.AllowUserToAddRows = false;
            tablaComisiones.AllowUserToDeleteRows = false;
            tablaComisiones.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tablaComisiones.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tablaComisiones.MultiSelect = false;
            tablaComisiones.RowHeadersVisible = false;
            tablaComisiones.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "IdRegla",
                Visible = false
            });
            var days = new List<DiaSemanaOpcion>();
            for (var day = 0; day < 7; day++)
                days.Add(new DiaSemanaOpcion
                {
                    Valor = day,
                    Texto = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName((DayOfWeek)day)
                });
            tablaComisiones.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "DiaSemana",
                HeaderText = "Día",
                DataSource = days,
                DisplayMember = "Texto",
                ValueMember = "Valor",
                ReadOnly = true,
                FillWeight = 105
            });
            tablaComisiones.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Porcentaje",
                HeaderText = "Porcentaje",
                FillWeight = 75
            });
        }

        private async Task<bool> CargarAsync(
            int? idSeleccionado,
            bool seleccionarPrimerOperario = true,
            bool mostrarError = true)
        {
            if (!clsConnection.EsAdministrador)
            {
                estado.Text = "Solo administradores pueden administrar operarios.";
                EstablecerOcupado(false);
                return false;
            }

            EstablecerOcupado(true);
            try
            {
                var catalogo = await controller.ObtenerAsync(lifetime.Token);
                if (IsDisposed) return false;
                setting = true;
                listaOperarios.DataSource = null;
                listaOperarios.DataSource = catalogo.Operarios ?? new List<OperarioAdministracionDTO>();
                listaOperarios.DisplayMember = "Texto";
                setting = false;
                loaded = true;
                var operario = catalogo.Operarios?.FirstOrDefault(row => row.IdOperario == idSeleccionado);
                if (operario != null)
                {
                    listaOperarios.SelectedItem = operario;
                    MostrarOperario(operario);
                }
                else if (seleccionarPrimerOperario && listaOperarios.Items.Count > 0)
                {
                    listaOperarios.SelectedIndex = 0;
                    MostrarOperario((OperarioAdministracionDTO)listaOperarios.SelectedItem);
                }
                else
                {
                    setting = true;
                    listaOperarios.ClearSelected();
                    selectedOperatorId = null;
                    LimpiarEditor(false);
                    setting = false;
                }
                if (listaOperarios.Items.Count == 0)
                    estado.Text = "No hay operarios registrados.";
                else if (listaOperarios.SelectedItem is OperarioAdministracionDTO seleccionado
                    && (seleccionado.Comisiones?.Select(row => row.DiaSemana).Distinct().Count() ?? 0) < 7)
                    estado.Text = "Complete los porcentajes de los días faltantes.";
                else
                    estado.Text = "Seleccione un operario o cree uno nuevo.";
                return true;
            }
            catch (Exception error)
            {
                setting = false;
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    loaded = false;
                    estado.Text = MostrarError(error);
                    if (mostrarError)
                        MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return false;
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void ListaOperarios_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (setting) return;
            var selected = listaOperarios.SelectedItem as OperarioAdministracionDTO;
            if (selected == null || selected.IdOperario == selectedOperatorId) return;
            if ((dirty || newOperator) && !ConfirmarDescartar())
            {
                setting = true;
                listaOperarios.SelectedItem = selectedOperatorId.HasValue
                    ? listaOperarios.Items.Cast<OperarioAdministracionDTO>()
                        .FirstOrDefault(row => row.IdOperario == selectedOperatorId.Value)
                    : null;
                setting = false;
                return;
            }
            MostrarOperario(selected);
        }

        private void MostrarOperario(OperarioAdministracionDTO operario)
        {
            setting = true;
            selectedOperatorId = operario.IdOperario;
            newOperator = false;
            nombres.Text = operario.Nombres ?? "";
            apellidos.Text = operario.Apellidos ?? "";
            email.Text = operario.Email ?? "";
            celular.Text = operario.Celular ?? "";
            activo.Checked = !operario.IsDelete;
            tablaComisiones.Rows.Clear();
            var comisiones = operario.Comisiones ?? new List<OperarioComisionAdministracionDTO>();
            var comisionesPorDia = comisiones
                .GroupBy(comision => comision.DiaSemana)
                .ToDictionary(grupo => grupo.Key, grupo => grupo.ToList());
            for (var day = 0; day < 7; day++)
            {
                if (comisionesPorDia.TryGetValue(day, out var reglas))
                {
                    foreach (var regla in reglas)
                        AgregarFila(regla);
                }
                else
                {
                    tablaComisiones.Rows.Add(null, day, "");
                }
            }
            foreach (var comision in comisiones.Where(row => row.DiaSemana < 0 || row.DiaSemana > 6))
                AgregarFila(comision);

            var diasConfigurados = comisiones
                .Select(comision => comision.DiaSemana)
                .Where(day => day >= 0 && day <= 6)
                .Distinct()
                .Count();
            estado.Text = diasConfigurados < 7
                ? "Complete los porcentajes de los días faltantes."
                : "Comisiones cargadas: " + comisiones.Count + ".";
            dirty = false;
            setting = false;
        }

        private void LimpiarEditor(bool inicializarSemana)
        {
            setting = true;
            newOperator = inicializarSemana;
            nombres.Clear();
            apellidos.Clear();
            email.Clear();
            celular.Clear();
            activo.Checked = true;
            tablaComisiones.Rows.Clear();
            if (inicializarSemana)
            {
                for (var day = 0; day < 7; day++)
                    tablaComisiones.Rows.Add(null, day, "");
            }
            dirty = false;
            setting = false;
        }

        private void AgregarFila(OperarioComisionAdministracionDTO comision)
        {
            tablaComisiones.Rows.Add(
                comision.IdOperarioComision > 0 ? (object)comision.IdOperarioComision.Value : null,
                comision.DiaSemana,
                comision.Porcentaje.ToString(CultureInfo.CurrentCulture));
        }

        private void CrearNuevo()
        {
            if ((dirty || newOperator) && !ConfirmarDescartar()) return;
            setting = true;
            listaOperarios.ClearSelected();
            selectedOperatorId = null;
            setting = false;
            LimpiarEditor(true);
            dirty = true;
            estado.Text = "Ingrese los datos y la comisión para cada día.";
            ActualizarBotones();
        }

        private async Task GuardarAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy) return;
            EstablecerOcupado(true);
            try
            {
                var creating = newOperator;
                var request = CrearSolicitud();
                var saved = await controller.GuardarAsync(selectedOperatorId, request, lifetime.Token);
                dirty = false;
                newOperator = false;
                if (creating)
                {
                    var refreshSucceeded = await CargarAsync(null, false, false);
                    var refreshError = estado.Text;
                    setting = true;
                    listaOperarios.ClearSelected();
                    selectedOperatorId = null;
                    LimpiarEditor(false);
                    setting = false;
                    estado.Text = refreshSucceeded
                        ? "Operario y comisiones guardados. El formulario está listo para otro registro."
                        : "Operario y comisiones guardados, pero no se pudo actualizar la lista. " + refreshError;
                    if (!refreshSucceeded)
                        MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    await CargarAsync(saved.IdOperario);
                    estado.Text = "Operario y comisiones guardados.";
                }
            }
            catch (Exception error)
            {
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    estado.Text = MostrarError(error);
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private GuardarOperarioAdministracionDTO CrearSolicitud()
        {
            tablaComisiones.EndEdit();
            if (string.IsNullOrWhiteSpace(nombres.Text) || string.IsNullOrWhiteSpace(apellidos.Text))
                throw new IOException("Ingrese los nombres y apellidos del operario.");
            var solicitud = new GuardarOperarioAdministracionDTO
            {
                Nombres = nombres.Text.Trim().ToUpperInvariant(),
                Apellidos = apellidos.Text.Trim().ToUpperInvariant(),
                Email = string.IsNullOrWhiteSpace(email.Text) ? null : email.Text.Trim().ToLowerInvariant(),
                Celular = string.IsNullOrWhiteSpace(celular.Text) ? null : celular.Text.Trim(),
                IsDelete = !activo.Checked
            };
            foreach (DataGridViewRow row in tablaComisiones.Rows)
            {
                if (row.IsNewRow) continue;
                if (!int.TryParse(Convert.ToString(row.Cells["DiaSemana"].Value), out var day)
                    || day < 0 || day > 6)
                    throw new IOException("Seleccione un día válido para cada comisión.");
                var percentText = Convert.ToString(row.Cells["Porcentaje"].Value);
                if (!decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.CurrentCulture, out var percent)
                    && !decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent))
                    throw new IOException("Ingrese un porcentaje válido para cada día.");
                if (percent <= 0 || percent > 100)
                    throw new IOException("Cada porcentaje debe ser mayor que 0 y menor o igual que 100.");

                var idValue = row.Cells["IdRegla"].Value;
                int? ruleId = idValue == null || idValue == DBNull.Value
                    ? (int?)null : Convert.ToInt32(idValue, CultureInfo.InvariantCulture);
                solicitud.Comisiones.Add(new OperarioComisionAdministracionDTO
                {
                    IdOperarioComision = ruleId,
                    DiaSemana = day,
                    Porcentaje = percent
                });
            }

            if (solicitud.Comisiones.Count != 7
                || Enumerable.Range(0, 7).Any(day => solicitud.Comisiones.Count(rule => rule.DiaSemana == day) != 1))
                throw new IOException("Debe configurar exactamente una comisión para cada día de la semana.");
            return solicitud;
        }

        private void MarcarCambio()
        {
            if (setting) return;
            dirty = true;
            estado.Text = "Hay cambios sin guardar.";
            ActualizarBotones();
        }

        private bool ConfirmarDescartar()
        {
            return MessageBox.Show(this, "Descartar los cambios sin guardar?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private static string MostrarError(Exception error)
        {
            if (error is IOException || error is UnauthorizedAccessException)
                return error.Message;
            return "No se pudo completar la operación. Verifique la conexión e intente nuevamente.";
        }

        private void EstablecerOcupado(bool valor)
        {
            busy = valor;
            UseWaitCursor = valor;
            listaOperarios.Enabled = !valor && clsConnection.EsAdministrador;
            nuevo.Enabled = recargar.Enabled = !valor && clsConnection.EsAdministrador;
            nombres.Enabled = apellidos.Enabled = email.Enabled = celular.Enabled = activo.Enabled =
                tablaComisiones.Enabled = !valor && clsConnection.EsAdministrador;
            ActualizarBotones();
        }

        private void ActualizarBotones()
        {
            guardar.Enabled = loaded && !busy && clsConnection.EsAdministrador && (dirty || newOperator);
            cerrar.Enabled = !busy;
        }

        private sealed class DiaSemanaOpcion
        {
            public int Valor { get; set; }
            public string Texto { get; set; } = string.Empty;
        }
    }
}
