using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Utilidades;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmAdministracionTiposVehiculo : FormularioConTema
    {
        private readonly TipoVehiculoAdministracionController controller =
            new TipoVehiculoAdministracionController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly DataGridView lista = new DataGridView();
        private readonly TextBox nombre = new TextBox();
        private readonly CheckBox activo = new CheckBox();
        private readonly Button nuevo = new Button();
        private readonly Button recargar = new Button();
        private readonly Button guardar = new Button();
        private readonly Button cambiarEstado = new Button();
        private readonly Button cerrar = new Button();
        private readonly Label estado = new Label();
        private List<TipoVehiculoAdministracionDTO> tipos = new List<TipoVehiculoAdministracionDTO>();
        private bool setting;
        private bool dirty;
        private bool loaded;
        private bool newType;
        private bool busy;
        private int? selectedId;

        public FrmAdministracionTiposVehiculo()
        {
            Text = "Administración de tipos de vehículo";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(900, 600);
            Size = new Size(1120, 720);
            ConstruirInterfaz();

            nombre.TextChanged += (_, __) => MarcarCambio();
            lista.SelectionChanged += Lista_SelectionChanged;
            nuevo.Click += (_, __) => CrearNuevo();
            recargar.Click += async (_, __) =>
            {
                if ((!dirty && !newType) || ConfirmarDescartar())
                    await CargarAsync(selectedId);
            };
            guardar.Click += async (_, __) => await GuardarAsync();
            cambiarEstado.Click += async (_, __) => await CambiarEstadoAsync();
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => await CargarAsync(null);
            FormClosing += (_, args) =>
            {
                if ((dirty || newType) && !ConfirmarDescartar())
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
                Text = "Registro y administración de tipos de vehículo",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0, 3, 0, 0)
            };
            nuevo.Text = "Nuevo tipo";
            recargar.Text = "Actualizar lista";
            nuevo.Width = 130;
            recargar.Width = 140;
            toolbar.Controls.Add(nuevo);
            toolbar.Controls.Add(recargar);
            root.Controls.Add(toolbar, 0, 1);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1,
                IsSplitterFixed = false,
                SplitterDistance = 470,
                SplitterWidth = 8,
                Panel1MinSize = 280
            };
            var listPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            listPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listPanel.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Tipos de vehículo",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            ConfigurarTabla();
            listPanel.Controls.Add(lista, 0, 1);
            split.Panel1.Controls.Add(listPanel);

            var editor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 0, 0, 0),
                ColumnCount = 1,
                RowCount = 2
            };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var fields = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 2, Height = 88 };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            AgregarCampo(fields, "Nombre del tipo:", nombre, 0);
            nombre.MaxLength = 50;
            activo.Text = "Tipo activo";
            activo.Dock = DockStyle.Fill;
            activo.Enabled = false;
            fields.Controls.Add(activo, 1, 1);

            var details = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 0)
            };
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            details.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            details.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Al desactivar, se conservan los turnos y tarifas históricos.",
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 0, 0);
            cambiarEstado.Text = "Desactivar tipo";
            cambiarEstado.Width = 150;
            details.Controls.Add(cambiarEstado, 1, 0);
            editor.Controls.Add(fields, 0, 0);
            editor.Controls.Add(details, 0, 1);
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
            actions.Controls.Add(cerrar);
            actions.Controls.Add(guardar);
            footer.Controls.Add(actions, 1, 0);
            root.Controls.Add(footer, 0, 3);
            Controls.Add(root);

            Shown += (_, __) =>
            {
                const int panel2MinSizeObjetivo = 360;
                var panel2MinSizeMaximo = Math.Max(
                    0, split.ClientSize.Width - split.Panel1MinSize - split.SplitterWidth);
                split.Panel2MinSize = Math.Min(panel2MinSizeObjetivo, panel2MinSizeMaximo);
                var splitterMaximo = split.ClientSize.Width - split.Panel2MinSize - split.SplitterWidth;
                split.SplitterDistance = Math.Max(
                    split.Panel1MinSize,
                    Math.Min(470, splitterMaximo));
            };
        }

        private void ConfigurarTabla()
        {
            lista.Dock = DockStyle.Fill;
            lista.AllowUserToAddRows = false;
            lista.AllowUserToDeleteRows = false;
            lista.AllowUserToResizeRows = false;
            lista.AutoGenerateColumns = false;
            lista.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            lista.ReadOnly = true;
            lista.RowHeadersVisible = false;
            lista.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            lista.MultiSelect = false;
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Id",
                HeaderText = "ID",
                DataPropertyName = "IdTipoVehiculo",
                FillWeight = 35
            });
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Nombre",
                HeaderText = "Nombre",
                DataPropertyName = "Nombre",
                FillWeight = 120
            });
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Estado",
                HeaderText = "Estado",
                DataPropertyName = "Estado",
                FillWeight = 55
            });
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

        private async Task CargarAsync(int? idSeleccionado)
        {
            if (!clsConnection.EsAdministrador)
            {
                estado.Text = "Solo administradores pueden administrar tipos de vehículo.";
                EstablecerOcupado(false);
                return;
            }

            EstablecerOcupado(true);
            try
            {
                tipos = await controller.ObtenerAsync(lifetime.Token);
                if (IsDisposed) return;

                setting = true;
                lista.DataSource = tipos.Select(tipo => new TipoFila(tipo)).ToList();
                setting = false;
                loaded = true;

                var seleccionado = tipos.FirstOrDefault(tipo => tipo.IdTipoVehiculo == idSeleccionado);
                if (seleccionado != null)
                {
                    SeleccionarFila(seleccionado.IdTipoVehiculo);
                    MostrarTipo(seleccionado);
                }
                else if (tipos.Count > 0)
                {
                    SeleccionarFila(tipos[0].IdTipoVehiculo);
                    MostrarTipo(tipos[0]);
                }
                else
                {
                    selectedId = null;
                    LimpiarEditor(false);
                }

                estado.Text = tipos.Count == 0
                    ? "No hay tipos de vehículo. Seleccione Nuevo tipo para crear uno."
                    : "Seleccione un tipo o cree uno nuevo.";
                ActualizarBotones();
            }
            catch (Exception error)
            {
                setting = false;
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    loaded = false;
                    estado.Text = error.Message;
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void SeleccionarFila(int id)
        {
            foreach (DataGridViewRow row in lista.Rows)
            {
                if (row.DataBoundItem is TipoFila fila && fila.Tipo.IdTipoVehiculo == id)
                {
                    lista.ClearSelection();
                    row.Selected = true;
                    if (row.Cells.Count > 0) lista.CurrentCell = row.Cells[0];
                    return;
                }
            }
        }

        private void Lista_SelectionChanged(object? sender, EventArgs e)
        {
            if (setting || !(lista.CurrentRow?.DataBoundItem is TipoFila fila))
                return;
            if (fila.Tipo.IdTipoVehiculo == selectedId)
                return;
            if ((dirty || newType) && !ConfirmarDescartar())
            {
                setting = true;
                if (selectedId.HasValue) SeleccionarFila(selectedId.Value);
                else lista.ClearSelection();
                setting = false;
                return;
            }
            MostrarTipo(fila.Tipo);
        }

        private void MostrarTipo(TipoVehiculoAdministracionDTO tipo)
        {
            setting = true;
            selectedId = tipo.IdTipoVehiculo;
            newType = false;
            nombre.Text = tipo.Nombre;
            activo.Checked = !tipo.IsDelete;
            dirty = false;
            setting = false;
            estado.Text = "Tipo cargado.";
            ActualizarBotones();
        }

        private void LimpiarEditor(bool crear)
        {
            setting = true;
            newType = crear;
            nombre.Clear();
            activo.Checked = true;
            dirty = false;
            setting = false;
            ActualizarBotones();
        }

        private void CrearNuevo()
        {
            if ((dirty || newType) && !ConfirmarDescartar()) return;
            setting = true;
            lista.ClearSelection();
            selectedId = null;
            setting = false;
            LimpiarEditor(true);
            estado.Text = "Ingrese el nombre del tipo de vehículo.";
            ActualizarBotones();
            nombre.Focus();
        }

        private async Task GuardarAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy) return;
            var value = nombre.Text.Trim();
            if (value.Length == 0)
            {
                estado.Text = "El nombre del tipo de vehículo es obligatorio.";
                nombre.Focus();
                return;
            }
            if (value.Length > 50)
            {
                estado.Text = "El nombre admite hasta 50 caracteres.";
                nombre.Focus();
                return;
            }

            var existing = tipos.FirstOrDefault(tipo => tipo.IdTipoVehiculo == selectedId);
            EstablecerOcupado(true);
            try
            {
                await controller.GuardarAsync(selectedId,
                    new GuardarTipoVehiculoAdministracionDTO
                    {
                        Nombre = value,
                        IsDelete = existing?.IsDelete ?? false
                    }, lifetime.Token);
                dirty = false;
                newType = false;
                await CargarAsync(null);
                if (!IsDisposed)
                {
                    LimpiarEditorDespuesDeGuardar();
                    estado.Text = loaded
                        ? "Tipo de vehículo guardado correctamente."
                        : "Tipo de vehículo guardado, pero no se pudo actualizar la lista. Pulse Actualizar lista para reintentar.";
                }
            }
            catch (Exception error)
            {
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    estado.Text = error.Message;
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void LimpiarEditorDespuesDeGuardar()
        {
            setting = true;
            lista.ClearSelection();
            selectedId = null;
            setting = false;
            LimpiarEditor(false);
        }

        private async Task CambiarEstadoAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy || !selectedId.HasValue || dirty)
                return;
            var tipo = tipos.FirstOrDefault(item => item.IdTipoVehiculo == selectedId.Value);
            if (tipo == null) return;

            var reactivar = tipo.IsDelete;
            var accion = reactivar ? "reactivar" : "desactivar";
            if (MessageBox.Show(this,
                "¿Desea " + accion + " el tipo de vehículo " + tipo.Nombre + "?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            EstablecerOcupado(true);
            try
            {
                if (reactivar)
                {
                    await controller.GuardarAsync(tipo.IdTipoVehiculo,
                        new GuardarTipoVehiculoAdministracionDTO { Nombre = tipo.Nombre, IsDelete = false },
                        lifetime.Token);
                }
                else
                {
                    await controller.DesactivarAsync(tipo.IdTipoVehiculo, lifetime.Token);
                }
                await CargarAsync(tipo.IdTipoVehiculo);
                if (!IsDisposed && loaded)
                    estado.Text = reactivar ? "Tipo de vehículo reactivado." : "Tipo de vehículo desactivado.";
            }
            catch (Exception error)
            {
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    estado.Text = error.Message;
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void MarcarCambio()
        {
            if (setting) return;
            dirty = true;
            estado.Text = "Hay cambios sin guardar.";
            ActualizarBotones();
        }

        private void ActualizarBotones()
        {
            if (busy) return;
            var tipo = tipos.FirstOrDefault(item => item.IdTipoVehiculo == selectedId);
            guardar.Enabled = loaded && dirty;
            nuevo.Enabled = loaded;
            recargar.Enabled = true;
            cambiarEstado.Enabled = loaded && tipo != null && !dirty;
            cambiarEstado.Text = tipo?.IsDelete == true ? "Reactivar tipo" : "Desactivar tipo";
            nombre.Enabled = loaded;
        }

        private void EstablecerOcupado(bool value)
        {
            busy = value;
            lista.Enabled = !value;
            nombre.Enabled = !value && loaded;
            cerrar.Enabled = !value;
            if (!value) ActualizarBotones();
            else
            {
                nuevo.Enabled = false;
                recargar.Enabled = false;
                guardar.Enabled = false;
                cambiarEstado.Enabled = false;
            }
        }

        private bool ConfirmarDescartar() =>
            MessageBox.Show(this, "¿Descartar los cambios sin guardar?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        private sealed class TipoFila
        {
            public TipoFila(TipoVehiculoAdministracionDTO tipo) => Tipo = tipo;
            public TipoVehiculoAdministracionDTO Tipo { get; }
            public int IdTipoVehiculo => Tipo.IdTipoVehiculo;
            public string Nombre => Tipo.Nombre;
            public string Estado => Tipo.Estado;
        }
    }
}
