using CarWash.Controladores;
using CarWash.DTOs;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmPlantillasWhatsAppManual : FormularioConTema
    {
        private sealed class TipoPlantilla
        {
            public string Codigo { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string Marcadores { get; set; } = string.Empty;
        }

        private readonly PlantillasWhatsAppManualController controller = new PlantillasWhatsAppManualController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly ComboBox tipo = new ComboBox();
        private readonly TextBox contenido = new TextBox();
        private readonly CheckBox activa = new CheckBox();
        private readonly Label marcadores = new Label();
        private readonly Label estado = new Label();
        private readonly Button recargar = new Button();
        private readonly Button guardar = new Button();
        private readonly Button cerrar = new Button();
        private readonly List<TipoPlantilla> tipos = new List<TipoPlantilla>
        {
            new TipoPlantilla
            {
                Codigo = "INGRESO",
                Nombre = "Ingreso de vehículo",
                Marcadores = "{NombreCliente}, {NombreAutolavado}, {Placa}, {Marca}, {Servicios}, {Total}, {CodigoRetiro}"
            },
            new TipoPlantilla
            {
                Codigo = "VEHICULO_LISTO",
                Nombre = "Vehículo listo",
                Marcadores = "{NombreCliente}, {NombreAutolavado}, {Placa}"
            },
            new TipoPlantilla
            {
                Codigo = "RECORDATORIO_FIN_JORNADA",
                Nombre = "Recordatorio de fin de jornada",
                Marcadores = "{NombreCliente}, {NombreAutolavado}, {Placa}"
            }
        };
        private Dictionary<string, PlantillaWhatsAppManualDTO> plantillas =
            new Dictionary<string, PlantillaWhatsAppManualDTO>(StringComparer.Ordinal);
        private readonly HashSet<string> cambios = new HashSet<string>(StringComparer.Ordinal);
        private bool actualizandoEditor;
        private bool ocupado;

        public FrmPlantillasWhatsAppManual()
        {
            Text = "Plantillas de WhatsApp";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(760, 560);
            Size = new Size(980, 720);
            ConstruirInterfaz();

            tipo.SelectedIndexChanged += (_, __) => MostrarSeleccion();
            contenido.TextChanged += (_, __) => RegistrarCambio();
            activa.CheckedChanged += (_, __) => RegistrarCambio();
            recargar.Click += async (_, __) =>
            {
                if (!ConfirmarDescartar()) return;
                await CargarAsync();
            };
            guardar.Click += async (_, __) => await GuardarAsync();
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => await CargarAsync();
            FormClosing += (_, args) =>
            {
                if (cambios.Count > 0 && MessageBox.Show(this,
                    "Hay cambios sin guardar. ¿Desea cerrar sin guardarlos?",
                    "Plantillas de WhatsApp", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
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
                Padding = new Padding(18),
                ColumnCount = 1,
                RowCount = 6
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Administración de mensajes manuales de WhatsApp",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var selector = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 0)
            };
            selector.Controls.Add(new Label
            {
                Text = "Tipo de mensaje:",
                AutoSize = true,
                Margin = new Padding(0, 8, 10, 0)
            });
            tipo.DropDownStyle = ComboBoxStyle.DropDownList;
            tipo.Width = 290;
            tipo.DisplayMember = nameof(TipoPlantilla.Nombre);
            tipo.ValueMember = nameof(TipoPlantilla.Codigo);
            tipo.DataSource = tipos;
            selector.Controls.Add(tipo);
            activa.Text = "Plantilla activa";
            activa.AutoSize = true;
            activa.Margin = new Padding(20, 7, 0, 0);
            selector.Controls.Add(activa);
            root.Controls.Add(selector, 0, 1);

            marcadores.Dock = DockStyle.Fill;
            marcadores.TextAlign = ContentAlignment.MiddleLeft;
            marcadores.ForeColor = Color.FromArgb(75, 85, 99);
            root.Controls.Add(marcadores, 0, 2);

            root.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Escriba el mensaje usando los marcadores permitidos. El contenido se abrirá como borrador; no se enviará automáticamente.",
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(75, 85, 99)
            }, 0, 3);

            contenido.Multiline = true;
            contenido.AcceptsReturn = true;
            contenido.AcceptsTab = true;
            contenido.ScrollBars = ScrollBars.Vertical;
            contenido.WordWrap = true;
            contenido.Dock = DockStyle.Fill;
            contenido.Font = new Font("Segoe UI", 11);
            root.Controls.Add(contenido, 0, 4);

            estado.Dock = DockStyle.Fill;
            estado.TextAlign = ContentAlignment.MiddleLeft;
            estado.AutoEllipsis = true;
            estado.ForeColor = Color.FromArgb(55, 65, 81);
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 12, 0, 0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Controls.Add(estado, 0, 0);
            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            guardar.Text = "Guardar plantilla";
            guardar.Width = 145;
            guardar.Margin = new Padding(3, 0, 3, 0);
            recargar.Text = "Recargar";
            recargar.Width = 105;
            recargar.Margin = new Padding(3, 0, 3, 0);
            cerrar.Text = "Cerrar";
            cerrar.Width = 90;
            cerrar.Margin = new Padding(3, 0, 3, 0);
            buttons.Controls.Add(cerrar);
            buttons.Controls.Add(guardar);
            buttons.Controls.Add(recargar);
            footer.Controls.Add(buttons, 1, 0);
            root.Controls.Add(footer, 0, 5);
            Controls.Add(root);
        }

        private async Task CargarAsync()
        {
            if (ocupado) return;
            EstablecerOcupado(true);
            estado.Text = "Cargando plantillas...";
            try
            {
                var result = await controller.ConsultarAdministracionAsync(lifetime.Token);
                var loaded = result.ToDictionary(item => item.Tipo, StringComparer.Ordinal);
                var missing = tipos.Where(item => !loaded.ContainsKey(item.Codigo)).Select(item => item.Codigo).ToArray();
                if (missing.Length > 0)
                    throw new InvalidOperationException("Faltan plantillas del servidor: " + string.Join(", ", missing));
                plantillas = loaded;
                cambios.Clear();
                MostrarSeleccion();
                estado.Text = "Plantillas cargadas.";
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                estado.Text = "No se pudieron cargar las plantillas.";
                MessageBox.Show(this, error.Message, "Plantillas de WhatsApp",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private async Task GuardarAsync()
        {
            var seleccionado = tipo.SelectedItem as TipoPlantilla;
            if (ocupado || seleccionado == null || !plantillas.TryGetValue(seleccionado.Codigo, out var item))
                return;
            EstablecerOcupado(true);
            estado.Text = "Guardando plantilla...";
            try
            {
                var saved = await controller.GuardarAsync(
                    seleccionado.Codigo, item.Contenido, item.Activa, lifetime.Token);
                plantillas[seleccionado.Codigo] = saved;
                cambios.Remove(seleccionado.Codigo);
                MostrarSeleccion();
                estado.Text = "Plantilla guardada.";
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                estado.Text = "No se pudo guardar la plantilla.";
                MessageBox.Show(this, error.Message, "Plantillas de WhatsApp",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void MostrarSeleccion()
        {
            if (actualizandoEditor) return;
            var selected = tipo.SelectedItem as TipoPlantilla;
            if (selected == null) return;
            actualizandoEditor = true;
            try
            {
                marcadores.Text = "Marcadores permitidos: " + selected.Marcadores;
                if (plantillas.TryGetValue(selected.Codigo, out var item))
                {
                    contenido.Text = item.Contenido;
                    activa.Checked = item.Activa;
                }
                else
                {
                    contenido.Clear();
                    activa.Checked = false;
                }
            }
            finally { actualizandoEditor = false; }
        }

        private void RegistrarCambio()
        {
            if (actualizandoEditor) return;
            var selected = tipo.SelectedItem as TipoPlantilla;
            if (selected == null || !plantillas.TryGetValue(selected.Codigo, out var item)) return;
            item.Contenido = contenido.Text;
            item.Activa = activa.Checked;
            cambios.Add(selected.Codigo);
            estado.Text = "Hay cambios sin guardar.";
        }

        private bool ConfirmarDescartar()
        {
            return cambios.Count == 0 || MessageBox.Show(this,
                "Hay cambios sin guardar. ¿Desea descartarlos y recargar?",
                "Plantillas de WhatsApp", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private void EstablecerOcupado(bool valor)
        {
            ocupado = valor;
            tipo.Enabled = !valor;
            contenido.Enabled = !valor;
            activa.Enabled = !valor;
            recargar.Enabled = !valor;
            guardar.Enabled = !valor && tipo.SelectedItem is TipoPlantilla selected && plantillas.ContainsKey(selected.Codigo);
        }
    }
}
