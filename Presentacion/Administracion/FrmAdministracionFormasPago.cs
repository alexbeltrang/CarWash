using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Utilidades;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmAdministracionFormasPago : FormularioConTema
    {
        private readonly FormaPagoAdministracionController controller = new FormaPagoAdministracionController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly DataGridView lista = new DataGridView();
        private readonly ComboBox categoria = new ComboBox();
        private readonly Button recargar = new Button();
        private readonly Button guardar = new Button();
        private readonly Button cerrar = new Button();
        private readonly Label estado = new Label();
        private List<FormaPagoAdministracionDTO> formasPago = new List<FormaPagoAdministracionDTO>();
        private bool loaded;
        private bool busy;

        public FrmAdministracionFormasPago()
        {
            Text = "Administración de formas de pago";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(850, 560);
            Size = new Size(1000, 650);
            ConstruirInterfaz();

            recargar.Click += async (_, __) => await CargarAsync();
            guardar.Click += async (_, __) => await GuardarAsync();
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => await CargarAsync();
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
                Text = "Registro y administración de formas de pago",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0, 3, 0, 0)
            };
            recargar.Text = "Actualizar lista";
            recargar.Width = 140;
            toolbar.Controls.Add(recargar);
            root.Controls.Add(toolbar, 0, 1);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1,
                SplitterDistance = 460,
                Panel1MinSize = 280
            };
            var listPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            listPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listPanel.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Formas de pago registradas",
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
                RowCount = 3
            };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Categoría estándar faltante:",
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            categoria.DropDownStyle = ComboBoxStyle.DropDownList;
            categoria.Dock = DockStyle.Fill;
            editor.Controls.Add(categoria, 0, 1);
            editor.Controls.Add(new Label
            {
                Dock = DockStyle.Top,
                Text = "Las categorías registradas son fijas y no se pueden renombrar ni eliminar.",
                AutoSize = true,
                Padding = new Padding(0, 8, 0, 0)
            }, 0, 2);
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
                Name = "IdFormaPago",
                HeaderText = "ID",
                DataPropertyName = "IdFormaPago",
                FillWeight = 35
            });
            lista.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Nombre",
                HeaderText = "Nombre",
                DataPropertyName = "Nombre",
                FillWeight = 120
            });
        }

        private async Task CargarAsync()
        {
            if (!clsConnection.EsAdministrador)
            {
                loaded = false;
                estado.Text = "Solo administradores pueden administrar formas de pago.";
                EstablecerOcupado(false);
                return;
            }

            EstablecerOcupado(true);
            try
            {
                var error = await CargarCatalogoAsync();
                if (error != null && !IsDisposed && !lifetime.IsCancellationRequested)
                {
                    estado.Text = MostrarError(error);
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private async Task<Exception?> CargarCatalogoAsync()
        {
            try
            {
                formasPago = await controller.ObtenerAsync(lifetime.Token);
                if (IsDisposed) return null;
                lista.DataSource = null;
                lista.DataSource = formasPago;
                ActualizarCategorias();
                loaded = true;
                estado.Text = formasPago.Count == 0
                    ? "No hay formas de pago registradas."
                    : categoria.Items.Count == 0
                        ? "Todas las categorías estándar ya están registradas."
                        : "Seleccione una categoría faltante para agregarla.";
                return null;
            }
            catch (Exception error)
            {
                if (!IsDisposed && !lifetime.IsCancellationRequested) loaded = false;
                return error;
            }
        }

        private void ActualizarCategorias()
        {
            var existentes = new HashSet<string>(
                formasPago.Select(forma => Canonicalizar(forma.Nombre))
                    .OfType<string>(),
                StringComparer.Ordinal);
            var faltantes = System.Enum.GetNames(typeof(CarWash.Enum.FormaPago))
                .Where(nombre => !existentes.Contains(nombre.ToUpperInvariant()))
                .ToList();
            categoria.DataSource = null;
            categoria.DataSource = faltantes;
            categoria.SelectedIndex = -1;
        }

        private async Task GuardarAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy
                || categoria.SelectedItem is not string nombre)
                return;

            EstablecerOcupado(true);
            try
            {
                await controller.GuardarAsync(
                    new GuardarFormaPagoAdministracionDTO { Nombre = nombre },
                    lifetime.Token);

                var errorRecarga = await CargarCatalogoAsync();
                categoria.SelectedIndex = -1;
                if (errorRecarga == null)
                {
                    estado.Text = "Forma de pago guardada y lista actualizada.";
                }
                else
                {
                    estado.Text = "La forma de pago se guardó, pero no se pudo actualizar la lista. "
                        + MostrarError(errorRecarga);
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        private static string? Canonicalizar(string? nombre)
        {
            var normalizado = new string((nombre ?? string.Empty).Normalize(NormalizationForm.FormD)
                .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                .ToArray()).Trim().ToUpperInvariant();
            return normalizado switch
            {
                "EFECTIVO" => "EFECTIVO",
                "TRANSFERENCIA" or "TRANSFERENCIAS" => "TRANSFERENCIA",
                "DATAFONO" => "DATAFONO",
                "CREDITO" => "CREDITO",
                _ => null
            };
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
            lista.Enabled = !valor && clsConnection.EsAdministrador;
            recargar.Enabled = !valor && clsConnection.EsAdministrador;
            categoria.Enabled = !valor && loaded && categoria.Items.Count > 0
                && clsConnection.EsAdministrador;
            guardar.Enabled = !valor && loaded && categoria.Items.Count > 0
                && clsConnection.EsAdministrador;
            cerrar.Enabled = !valor;
        }
    }
}
