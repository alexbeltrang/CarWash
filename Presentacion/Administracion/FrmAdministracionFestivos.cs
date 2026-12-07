using CarWash.Database;
using CarWash.Entidades;
using CarWash.Utilidades;
using System;
using System.Linq;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmAdministracionFestivos : FormularioConTema
    {
        private readonly DataGridView lista = new DataGridView();
        private readonly DateTimePicker fecha = new DateTimePicker();
        private readonly CheckBox confirmarFechaInvalida = new CheckBox();
        private readonly TextBox descripcion = new TextBox();
        private readonly Label estado = new Label();
        private readonly Button nuevo = new Button();
        private readonly Button guardar = new Button();
        private readonly Button eliminar = new Button();
        private readonly Button recargar = new Button();
        private readonly Button cerrar = new Button();
        private int? festivoSeleccionado;
        private DateTime? fechaOriginal;
        private bool fechaAlmacenadaInvalida;
        private bool actualizando;
        private bool cambiosPendientes;

        public FrmAdministracionFestivos()
        {
            Text = "Administración de festivos";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new System.Drawing.Size(760, 500);
            Size = new System.Drawing.Size(900, 600);
            ConstruirInterfaz();

            lista.SelectionChanged += Lista_SelectionChanged;
            fecha.ValueChanged += (_, __) =>
            {
                if (actualizando)
                    return;
                if (fechaAlmacenadaInvalida && confirmarFechaInvalida.Checked)
                {
                    actualizando = true;
                    confirmarFechaInvalida.Checked = false;
                    actualizando = false;
                }
                MarcarCambio();
            };
            confirmarFechaInvalida.CheckedChanged += (_, __) => MarcarCambio();
            descripcion.TextChanged += (_, __) => MarcarCambio();
            nuevo.Click += (_, __) => CrearNuevo();
            guardar.Click += (_, __) => Guardar();
            eliminar.Click += (_, __) => Eliminar();
            recargar.Click += (_, __) =>
            {
                if (ConfirmarDescartar())
                    CargarFestivos(festivoSeleccionado);
            };
            cerrar.Click += (_, __) => Close();
            Load += (_, __) =>
            {
                if (!VerificarAdministrador())
                {
                    Close();
                    return;
                }
                CargarFestivos();
            };
            FormClosing += (_, args) =>
            {
                if (cambiosPendientes && !ConfirmarDescartar())
                    args.Cancel = true;
            };
        }

        private void ConstruirInterfaz()
        {
            var contenedor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 3
            };
            contenedor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            contenedor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenedor.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

            contenedor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Registro y administración de festivos",
                Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 0);

            var panelPrincipal = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1
            };

            var panelLista = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            panelLista.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            panelLista.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panelLista.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Festivos registrados",
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 0);

            lista.Dock = DockStyle.Fill;
            lista.AutoGenerateColumns = false;
            lista.AllowUserToAddRows = false;
            lista.AllowUserToDeleteRows = false;
            lista.ReadOnly = true;
            lista.MultiSelect = false;
            lista.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            lista.RowHeadersVisible = false;
            lista.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Festivos.Fecha),
                HeaderText = "Fecha",
                FillWeight = 35,
                DefaultCellStyle = { Format = "dd/MM/yyyy" }
            });
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Festivos.Descripcion),
                HeaderText = "Descripción",
                FillWeight = 65
            });
            lista.CellFormatting += (_, args) =>
            {
                if (args.ColumnIndex == 0 && args.Value is DateTime value
                    && (value < fecha.MinDate || value > fecha.MaxDate))
                {
                    args.Value = "Fecha inválida";
                    args.FormattingApplied = true;
                }
            };
            panelLista.Controls.Add(lista, 0, 1);
            panelPrincipal.Panel1.Controls.Add(panelLista);

            var editor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 0, 0, 0),
                ColumnCount = 1,
                RowCount = 6
            };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Datos del festivo",
                Font = new System.Drawing.Font("Segoe UI", 11, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 0);
            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Fecha",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 1);
            fecha.Dock = DockStyle.Left;
            fecha.Format = DateTimePickerFormat.Custom;
            fecha.CustomFormat = "dd/MM/yyyy";
            fecha.Width = 180;
            editor.Controls.Add(fecha, 0, 2);
            confirmarFechaInvalida.Dock = DockStyle.Fill;
            confirmarFechaInvalida.Text = "Confirmo reemplazar la fecha inválida";
            confirmarFechaInvalida.Visible = false;
            editor.Controls.Add(confirmarFechaInvalida, 0, 3);
            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Descripción",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, 4);
            descripcion.Dock = DockStyle.Top;
            editor.Controls.Add(descripcion, 0, 5);
            panelPrincipal.Panel2.Controls.Add(editor);
            contenedor.Controls.Add(panelPrincipal, 0, 1);

            var pie = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            pie.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pie.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
            estado.Dock = DockStyle.Fill;
            estado.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            pie.Controls.Add(estado, 0, 0);

            var acciones = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            nuevo.Text = "Nuevo";
            guardar.Text = "Guardar";
            eliminar.Text = "Eliminar";
            recargar.Text = "Recargar";
            cerrar.Text = "Cerrar";
            foreach (var boton in new[] { cerrar, recargar, eliminar, guardar, nuevo })
            {
                boton.AutoSize = true;
                acciones.Controls.Add(boton);
            }
            pie.Controls.Add(acciones, 1, 0);
            contenedor.Controls.Add(pie, 0, 2);
            Controls.Add(contenedor);

            Shown += (_, __) =>
            {
                var distanciaInicial = Math.Min(360,
                    panelPrincipal.ClientSize.Width - panelPrincipal.SplitterWidth - 25);
                if (distanciaInicial > 0)
                    panelPrincipal.SplitterDistance = distanciaInicial;
                panelPrincipal.Panel1MinSize = 260;
                panelPrincipal.Panel2MinSize = 320;
                var distanciaMaxima = panelPrincipal.ClientSize.Width
                    - panelPrincipal.SplitterWidth - panelPrincipal.Panel2MinSize;
                if (distanciaMaxima >= panelPrincipal.Panel1MinSize)
                    panelPrincipal.SplitterDistance = Math.Min(distanciaInicial, distanciaMaxima);
            };
        }

        private void CargarFestivos(int? seleccionarId = null)
        {
            if (!VerificarAdministrador())
                return;

            try
            {
                var festivos = DatabaseHelper.Read<Festivos>()
                    .OrderBy(item => item.Fecha.Date)
                    .ThenBy(item => item.IdFestivo)
                    .ToList();

                actualizando = true;
                lista.DataSource = null;
                lista.DataSource = festivos;
                var seleccionado = seleccionarId.HasValue
                    ? festivos.FirstOrDefault(item => item.IdFestivo == seleccionarId.Value)
                    : festivos.FirstOrDefault();
                if (seleccionado != null)
                {
                    var fila = lista.Rows.Cast<DataGridViewRow>()
                        .FirstOrDefault(row => row.DataBoundItem is Festivos item
                            && item.IdFestivo == seleccionado.IdFestivo);
                    if (fila != null)
                    {
                        fila.Selected = true;
                        lista.CurrentCell = fila.Cells[0];
                    }
                    CargarEditor(seleccionado);
                }
                else
                {
                    LimpiarEditor();
                }
                estado.Text = festivos.Count + " festivo(s) registrado(s).";
            }
            catch (Exception error)
            {
                estado.Text = "No se pudo cargar el listado.";
                MessageBox.Show(this, "No se pudieron cargar los festivos." + Environment.NewLine + error.Message,
                    "Error al cargar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                actualizando = false;
            }
        }

        private void Lista_SelectionChanged(object sender, EventArgs e)
        {
            if (actualizando || !(lista.CurrentRow?.DataBoundItem is Festivos seleccionado)
                || festivoSeleccionado == seleccionado.IdFestivo)
                return;

            if (!ConfirmarDescartar())
            {
                RestaurarSeleccion();
                return;
            }
            CargarEditor(seleccionado);
        }

        private void CargarEditor(Festivos festivo)
        {
            actualizando = true;
            festivoSeleccionado = festivo.IdFestivo;
            fechaOriginal = festivo.Fecha.Date;
            fechaAlmacenadaInvalida = festivo.Fecha < fecha.MinDate || festivo.Fecha > fecha.MaxDate;
            fecha.Value = fechaAlmacenadaInvalida ? DateTime.Today : festivo.Fecha.Date;
            confirmarFechaInvalida.Checked = false;
            confirmarFechaInvalida.Visible = fechaAlmacenadaInvalida;
            descripcion.Text = festivo.Descripcion ?? "";
            cambiosPendientes = false;
            estado.Text = fechaAlmacenadaInvalida
                ? "La fecha guardada es inválida. Revísela antes de guardar."
                : "Festivo seleccionado.";
            actualizando = false;
        }

        private void CrearNuevo()
        {
            if (!ConfirmarDescartar())
                return;
            actualizando = true;
            festivoSeleccionado = null;
            fechaOriginal = null;
            fechaAlmacenadaInvalida = false;
            confirmarFechaInvalida.Checked = false;
            confirmarFechaInvalida.Visible = false;
            lista.ClearSelection();
            lista.CurrentCell = null;
            fecha.Value = DateTime.Today;
            descripcion.Clear();
            cambiosPendientes = false;
            estado.Text = "Ingrese la fecha y descripción del festivo.";
            actualizando = false;
            descripcion.Focus();
        }

        private void Guardar()
        {
            if (!VerificarAdministrador())
                return;

            var nombre = descripcion.Text.Trim();
            if (nombre.Length == 0)
            {
                MessageBox.Show(this, "Ingrese la descripción del festivo.", "Dato requerido",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                descripcion.Focus();
                return;
            }
            if (fechaAlmacenadaInvalida && !confirmarFechaInvalida.Checked)
            {
                MessageBox.Show(this, "Seleccione una fecha válida y confirme la corrección antes de guardar.",
                    "Debe corregir la fecha", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                fecha.Focus();
                return;
            }

            try
            {
                var fechaElegida = fecha.Value.Date;
                var existente = DatabaseHelper.Read<Festivos>()
                    .FirstOrDefault(item => item.Fecha.Date == fechaElegida
                        && item.IdFestivo != festivoSeleccionado);
                if (existente != null)
                {
                    MessageBox.Show(this, "Ya existe un festivo registrado para esa fecha.",
                        "Fecha duplicada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var festivo = new Festivos
                {
                    IdFestivo = festivoSeleccionado ?? 0,
                    Fecha = fechaElegida,
                    Descripcion = nombre
                };
                var guardado = festivoSeleccionado.HasValue
                    ? DatabaseHelper.Update(festivo)
                    : DatabaseHelper.Insert(festivo);
                if (!guardado)
                    throw new InvalidOperationException("No se guardó ningún registro de festivo.");

                var idGuardado = festivo.IdFestivo;
                cambiosPendientes = false;
                estado.Text = "Festivo guardado.";
                CargarFestivos(idGuardado);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "No se pudo guardar el festivo." + Environment.NewLine + error.Message,
                    "Error al guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Eliminar()
        {
            if (!VerificarAdministrador())
                return;
            if (!festivoSeleccionado.HasValue)
            {
                MessageBox.Show(this, "Seleccione un festivo para eliminar.", "Selección requerida",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cambiosPendientes && !ConfirmarDescartar())
                return;

            var fechaTexto = fechaAlmacenadaInvalida
                ? "con fecha inválida"
                : "del " + (fechaOriginal ?? fecha.Value.Date).ToString("dd/MM/yyyy");
            if (MessageBox.Show(this, "¿Desea eliminar el festivo " + fechaTexto + "?",
                    "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                var festivo = new Festivos { IdFestivo = festivoSeleccionado.Value };
                if (!DatabaseHelper.Delete(festivo))
                    throw new InvalidOperationException("No se eliminó ningún registro de festivo.");
                cambiosPendientes = false;
                festivoSeleccionado = null;
                estado.Text = "Festivo eliminado.";
                CargarFestivos();
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "No se pudo eliminar el festivo." + Environment.NewLine + error.Message,
                    "Error al eliminar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ConfirmarDescartar()
        {
            if (!cambiosPendientes)
                return true;
            var respuesta = MessageBox.Show(this, "Hay cambios sin guardar. ¿Desea descartarlos?",
                "Cambios pendientes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            return respuesta == DialogResult.Yes;
        }

        private void RestaurarSeleccion()
        {
            actualizando = true;
            lista.ClearSelection();
            if (festivoSeleccionado.HasValue)
            {
                var fila = lista.Rows.Cast<DataGridViewRow>()
                    .FirstOrDefault(row => row.DataBoundItem is Festivos item
                        && item.IdFestivo == festivoSeleccionado.Value);
                if (fila != null)
                {
                    fila.Selected = true;
                    lista.CurrentCell = fila.Cells[0];
                }
            }
            else
            {
                lista.CurrentCell = null;
            }
            actualizando = false;
        }

        private void LimpiarEditor()
        {
            festivoSeleccionado = null;
            fechaOriginal = null;
            fechaAlmacenadaInvalida = false;
            confirmarFechaInvalida.Checked = false;
            confirmarFechaInvalida.Visible = false;
            fecha.Value = DateTime.Today;
            descripcion.Clear();
            cambiosPendientes = false;
        }

        private void MarcarCambio()
        {
            if (actualizando)
                return;
            cambiosPendientes = true;
            estado.Text = "Cambios sin guardar.";
        }

        private bool VerificarAdministrador()
        {
            if (clsConnection.EsAdministrador)
                return true;
            MessageBox.Show(this, "Solo un administrador puede gestionar los festivos.",
                "Acceso denegado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}
