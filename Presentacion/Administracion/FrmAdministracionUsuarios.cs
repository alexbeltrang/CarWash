using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Utilidades;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public sealed class FrmAdministracionUsuarios : FormularioConTema
    {
        private readonly UsuarioAdministracionController controller = new UsuarioAdministracionController();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly DataGridView listaUsuarios = new DataGridView();
        private readonly TextBox nombreUsuario = new TextBox();
        private readonly TextBox nombres = new TextBox();
        private readonly TextBox apellidos = new TextBox();
        private readonly TextBox nombreVisible = new TextBox();
        private readonly TextBox correo = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly ComboBox perfil = new ComboBox();
        private readonly CheckBox activo = new CheckBox();
        private readonly Button nuevo = new Button();
        private readonly Button recargar = new Button();
        private readonly Button guardar = new Button();
        private readonly Button cambiarEstado = new Button();
        private readonly Button cerrar = new Button();
        private readonly Label estado = new Label();
        private List<UsuarioAdministracionDTO> usuarios = new List<UsuarioAdministracionDTO>();
        private List<PerfilAdministracionDTO> perfiles = new List<PerfilAdministracionDTO>();
        private bool setting;
        private bool dirty;
        private bool loaded;
        private bool newUser;
        private bool busy;
        private int? selectedUserId;

        public FrmAdministracionUsuarios()
        {
            Text = "Administración de usuarios";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(1080, 700);
            Size = new Size(1280, 820);
            ConstruirInterfaz();

            nombreUsuario.TextChanged += (_, __) => MarcarCambio();
            nombres.TextChanged += (_, __) => MarcarCambio();
            apellidos.TextChanged += (_, __) => MarcarCambio();
            nombreVisible.TextChanged += (_, __) => MarcarCambio();
            correo.TextChanged += (_, __) => MarcarCambio();
            password.TextChanged += (_, __) => MarcarCambio();
            perfil.SelectedValueChanged += (_, __) => MarcarCambio();
            listaUsuarios.SelectionChanged += ListaUsuarios_SelectionChanged;
            nuevo.Click += (_, __) => CrearNuevo();
            recargar.Click += async (_, __) =>
            {
                if ((!dirty && !newUser) || ConfirmarDescartar())
                    await CargarAsync(selectedUserId);
            };
            guardar.Click += async (_, __) => await GuardarAsync();
            cambiarEstado.Click += async (_, __) => await CambiarEstadoAsync();
            cerrar.Click += (_, __) => Close();
            Shown += async (_, __) => await CargarAsync(null);
            FormClosing += (_, args) =>
            {
                if ((dirty || newUser) && !ConfirmarDescartar())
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
                Text = "Registro y administración de usuarios",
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
            nuevo.Text = "Nuevo usuario";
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
                Text = "Usuarios registrados",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            ConfigurarTablaUsuarios();
            listPanel.Controls.Add(listaUsuarios, 0, 1);
            split.Panel1.Controls.Add(listPanel);

            var editor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 0, 0, 0),
                ColumnCount = 1,
                RowCount = 2
            };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 310));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7 };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var index = 0; index < 7; index++)
                fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 7));
            AgregarCampo(fields, "Nombre de usuario:", nombreUsuario, 0);
            AgregarCampo(fields, "Nombres:", nombres, 1);
            AgregarCampo(fields, "Apellidos:", apellidos, 2);
            AgregarCampo(fields, "Nombre visible:", nombreVisible, 3);
            AgregarCampo(fields, "Correo:", correo, 4);
            AgregarCampo(fields, "Perfil:", perfil, 5);
            AgregarCampo(fields, "Contraseña:", password, 6);
            nombreUsuario.MaxLength = 150;
            nombres.MaxLength = 80;
            apellidos.MaxLength = 80;
            nombreVisible.MaxLength = 150;
            correo.MaxLength = 500;
            password.UseSystemPasswordChar = true;
            perfil.DropDownStyle = ComboBoxStyle.DropDownList;
            activo.Text = "Cuenta activa";
            activo.Enabled = false;
            activo.Dock = DockStyle.Fill;

            var statePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(0, 8, 0, 0)
            };
            statePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            statePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            statePanel.Controls.Add(activo, 0, 0);
            statePanel.SetColumnSpan(activo, 2);
            var statusHelp = new Label
            {
                Dock = DockStyle.Fill,
                Text = "La contraseña queda oculta. Al editar, déjela vacía para conservar la actual.",
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            statePanel.Controls.Add(statusHelp, 0, 1);
            cambiarEstado.Text = "Desactivar usuario";
            cambiarEstado.Width = 160;
            statePanel.Controls.Add(cambiarEstado, 1, 1);
            editor.Controls.Add(fields, 0, 0);
            editor.Controls.Add(statePanel, 0, 1);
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
                const int panel2MinSizeObjetivo = 400;
                var panel2MinSizeMaximo = Math.Max(
                    0, split.ClientSize.Width - split.Panel1MinSize - split.SplitterWidth);
                split.Panel2MinSize = Math.Min(panel2MinSizeObjetivo, panel2MinSizeMaximo);

                var splitterMaximo = split.ClientSize.Width - split.Panel2MinSize - split.SplitterWidth;
                split.SplitterDistance = Math.Max(
                    split.Panel1MinSize,
                    Math.Min(470, splitterMaximo));
            };
        }

        private void ConfigurarTablaUsuarios()
        {
            listaUsuarios.Dock = DockStyle.Fill;
            listaUsuarios.AllowUserToAddRows = false;
            listaUsuarios.AllowUserToDeleteRows = false;
            listaUsuarios.AllowUserToResizeRows = false;
            listaUsuarios.AutoGenerateColumns = false;
            listaUsuarios.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            listaUsuarios.ReadOnly = true;
            listaUsuarios.RowHeadersVisible = false;
            listaUsuarios.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            listaUsuarios.MultiSelect = false;
            listaUsuarios.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Usuario",
                HeaderText = "Usuario",
                DataPropertyName = "NombreUsuario",
                FillWeight = 90
            });
            listaUsuarios.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Nombre",
                HeaderText = "Nombre",
                DataPropertyName = "NombreCompleto",
                FillWeight = 115
            });
            listaUsuarios.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Perfil",
                HeaderText = "Perfil",
                DataPropertyName = "NombrePerfil",
                FillWeight = 85
            });
            listaUsuarios.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Correo",
                HeaderText = "Correo",
                DataPropertyName = "Email",
                FillWeight = 105
            });
            listaUsuarios.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Estado",
                HeaderText = "Estado",
                DataPropertyName = "Estado",
                FillWeight = 65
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
                estado.Text = "Solo administradores pueden administrar usuarios.";
                EstablecerOcupado(false);
                return;
            }

            EstablecerOcupado(true);
            try
            {
                var catalogo = await controller.ObtenerAsync(lifetime.Token);
                if (IsDisposed) return;
                usuarios = catalogo.Usuarios;
                perfiles = catalogo.Perfiles;

                setting = true;
                perfil.DataSource = null;
                perfil.DataSource = perfiles;
                perfil.DisplayMember = "NombrePerfil";
                perfil.ValueMember = "PerfilId";
                listaUsuarios.DataSource = usuarios.Select(usuario => new UsuarioFila(usuario)).ToList();
                setting = false;
                loaded = true;

                var seleccionado = usuarios.FirstOrDefault(usuario => usuario.IdUser == idSeleccionado);
                if (seleccionado != null)
                {
                    SeleccionarFila(seleccionado.IdUser);
                    MostrarUsuario(seleccionado);
                }
                else if (usuarios.Count > 0)
                {
                    SeleccionarFila(usuarios[0].IdUser);
                    MostrarUsuario(usuarios[0]);
                }
                else
                {
                    selectedUserId = null;
                    LimpiarEditor(false);
                }

                estado.Text = perfiles.Count == 0
                    ? "No hay perfiles vigentes; no se pueden crear ni guardar usuarios."
                    : usuarios.Count == 0
                        ? "No hay usuarios registrados. Seleccione Nuevo usuario para crear uno."
                        : "Seleccione un usuario o cree uno nuevo.";
                ActualizarBotones();
            }
            catch (Exception error)
            {
                setting = false;
                if (!IsDisposed && !lifetime.IsCancellationRequested)
                {
                    loaded = false;
                    estado.Text = MostrarError(error);
                    MessageBox.Show(this, estado.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed) EstablecerOcupado(false);
            }
        }

        private void SeleccionarFila(int idUsuario)
        {
            foreach (DataGridViewRow row in listaUsuarios.Rows)
            {
                if (row.DataBoundItem is UsuarioFila fila && fila.Usuario.IdUser == idUsuario)
                {
                    listaUsuarios.ClearSelection();
                    row.Selected = true;
                    if (row.Cells.Count > 0)
                        listaUsuarios.CurrentCell = row.Cells[0];
                    return;
                }
            }
        }

        private void ListaUsuarios_SelectionChanged(object sender, EventArgs e)
        {
            if (setting || !(listaUsuarios.CurrentRow?.DataBoundItem is UsuarioFila fila))
                return;
            var selected = fila.Usuario;
            if (selected.IdUser == selectedUserId)
                return;
            if ((dirty || newUser) && !ConfirmarDescartar())
            {
                setting = true;
                if (selectedUserId.HasValue)
                    SeleccionarFila(selectedUserId.Value);
                else
                    listaUsuarios.ClearSelection();
                setting = false;
                return;
            }
            MostrarUsuario(selected);
        }

        private void MostrarUsuario(UsuarioAdministracionDTO usuario)
        {
            setting = true;
            selectedUserId = usuario.IdUser;
            newUser = false;
            nombreUsuario.Text = usuario.UserName ?? string.Empty;
            nombres.Text = usuario.Nombres ?? string.Empty;
            apellidos.Text = usuario.Apellidos ?? string.Empty;
            nombreVisible.Text = usuario.DisplayName ?? string.Empty;
            correo.Text = usuario.Email ?? string.Empty;
            password.Clear();
            activo.Checked = !usuario.IsDelete;
            var perfilActual = perfiles.FirstOrDefault(item => item.PerfilId == usuario.PerfilId);
            perfil.SelectedItem = perfilActual;
            dirty = false;
            setting = false;
            estado.Text = perfilActual == null
                ? "El perfil actual no está vigente. Seleccione un perfil vigente para guardar."
                : "Usuario cargado.";
            ActualizarBotones();
        }

        private void LimpiarEditor(bool crear)
        {
            setting = true;
            newUser = crear;
            nombreUsuario.Clear();
            nombres.Clear();
            apellidos.Clear();
            nombreVisible.Clear();
            correo.Clear();
            password.Clear();
            perfil.SelectedIndex = -1;
            activo.Checked = true;
            dirty = false;
            setting = false;
            ActualizarBotones();
        }

        private void CrearNuevo()
        {
            if ((dirty || newUser) && !ConfirmarDescartar())
                return;
            setting = true;
            listaUsuarios.ClearSelection();
            selectedUserId = null;
            setting = false;
            LimpiarEditor(true);
            estado.Text = perfiles.Count == 0
                ? "No hay perfiles vigentes. No se puede crear un usuario."
                : "Ingrese los datos, seleccione un perfil y defina una contraseña.";
            ActualizarBotones();
        }

        private async Task GuardarAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy)
                return;
            EstablecerOcupado(true);
            try
            {
                var solicitud = CrearSolicitud();
                var guardado = await controller.GuardarAsync(selectedUserId, solicitud, lifetime.Token);
                dirty = false;
                newUser = false;
                await CargarAsync(guardado.IdUser);
                if (!IsDisposed)
                    estado.Text = "Usuario guardado correctamente.";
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

        private GuardarUsuarioAdministracionDTO CrearSolicitud(bool? estadoEliminado = null)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario.Text)
                || string.IsNullOrWhiteSpace(nombres.Text)
                || string.IsNullOrWhiteSpace(apellidos.Text)
                || string.IsNullOrWhiteSpace(nombreVisible.Text)
                || string.IsNullOrWhiteSpace(correo.Text))
                throw new IOException("Complete el usuario, nombres, apellidos, nombre visible y correo.");
            if (!(perfil.SelectedItem is PerfilAdministracionDTO perfilSeleccionado))
                throw new IOException("Seleccione un perfil vigente.");
            if (newUser && string.IsNullOrWhiteSpace(password.Text))
                throw new IOException("La contraseña es obligatoria para crear un usuario.");

            var usuarioActual = usuarios.FirstOrDefault(item => item.IdUser == selectedUserId);
            return new GuardarUsuarioAdministracionDTO
            {
                UserName = nombreUsuario.Text.Trim(),
                Password = string.IsNullOrWhiteSpace(password.Text) ? null : password.Text,
                Nombres = nombres.Text.Trim(),
                Apellidos = apellidos.Text.Trim(),
                DisplayName = nombreVisible.Text.Trim(),
                Email = correo.Text.Trim(),
                PerfilId = perfilSeleccionado.PerfilId,
                IsDelete = estadoEliminado ?? usuarioActual?.IsDelete ?? false
            };
        }

        private async Task CambiarEstadoAsync()
        {
            if (!loaded || !clsConnection.EsAdministrador || busy || !selectedUserId.HasValue || dirty)
                return;
            var usuario = usuarios.FirstOrDefault(item => item.IdUser == selectedUserId.Value);
            if (usuario == null)
                return;

            if (!usuario.IsDelete)
            {
                if (MessageBox.Show(this,
                    "¿Desea desactivar la cuenta de " + usuario.UserName + "?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                EstablecerOcupado(true);
                try
                {
                    await controller.DesactivarAsync(usuario.IdUser, lifetime.Token);
                    await CargarAsync(usuario.IdUser);
                    if (!IsDisposed)
                        estado.Text = "Usuario desactivado.";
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
                return;
            }

            if (MessageBox.Show(this,
                "¿Desea reactivar la cuenta de " + usuario.UserName + "?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            EstablecerOcupado(true);
            try
            {
                var solicitud = CrearSolicitud(false);
                var guardado = await controller.GuardarAsync(usuario.IdUser, solicitud, lifetime.Token);
                await CargarAsync(guardado.IdUser);
                if (!IsDisposed)
                    estado.Text = "Usuario reactivado.";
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

        private void MarcarCambio()
        {
            if (setting)
                return;
            dirty = true;
            estado.Text = "Hay cambios sin guardar.";
            ActualizarBotones();
        }

        private void ActualizarBotones()
        {
            if (busy)
                return;
            guardar.Enabled = loaded && dirty && perfiles.Count > 0;
            nuevo.Enabled = loaded && perfiles.Count > 0;
            recargar.Enabled = true;
            var usuario = usuarios.FirstOrDefault(item => item.IdUser == selectedUserId);
            cambiarEstado.Enabled = loaded && usuario != null && !dirty
                && (!usuario.IsDelete || perfil.SelectedItem is PerfilAdministracionDTO);
            cambiarEstado.Text = usuario?.IsDelete == true ? "Reactivar usuario" : "Desactivar usuario";
            nombreUsuario.Enabled = loaded;
            nombres.Enabled = loaded;
            apellidos.Enabled = loaded;
            nombreVisible.Enabled = loaded;
            correo.Enabled = loaded;
            password.Enabled = loaded;
            perfil.Enabled = loaded && perfiles.Count > 0;
        }

        private void EstablecerOcupado(bool value)
        {
            busy = value;
            listaUsuarios.Enabled = !value;
            nombreUsuario.Enabled = !value && loaded;
            nombres.Enabled = !value && loaded;
            apellidos.Enabled = !value && loaded;
            nombreVisible.Enabled = !value && loaded;
            correo.Enabled = !value && loaded;
            password.Enabled = !value && loaded;
            perfil.Enabled = !value && loaded && perfiles.Count > 0;
            cerrar.Enabled = !value;
            if (!value)
                ActualizarBotones();
            else
            {
                nuevo.Enabled = false;
                recargar.Enabled = false;
                guardar.Enabled = false;
                cambiarEstado.Enabled = false;
            }
        }

        private bool ConfirmarDescartar()
        {
            return MessageBox.Show(this, "¿Descartar los cambios sin guardar?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private static string MostrarError(Exception error)
        {
            if (error is IOException || error is UnauthorizedAccessException)
                return error.Message;
            if (error is OperationCanceledException)
                return "La operación fue cancelada.";
            return "No se pudo completar la operación. " + error.Message;
        }

        private sealed class UsuarioFila
        {
            public UsuarioFila(UsuarioAdministracionDTO usuario)
            {
                Usuario = usuario;
            }

            public UsuarioAdministracionDTO Usuario { get; }
            public string NombreUsuario => Usuario.UserName;
            public string NombreCompleto => (Usuario.Nombres + " " + Usuario.Apellidos).Trim();
            public string NombrePerfil => Usuario.NombrePerfil;
            public string Email => Usuario.Email;
            public string Estado => Usuario.IsDelete ? "Desactivado" : "Activo";
        }
    }
}
