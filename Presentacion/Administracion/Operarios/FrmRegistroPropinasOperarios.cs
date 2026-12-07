using CarWash.Entidades;
using CarWash.DTOs;
using CarWash.Controladores;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public partial class FrmRegistroPropinasOperarios : CarWash.Presentacion.FormularioConTema
    {
        private readonly CajaComandosClient comandos = new CajaComandosClient();
        private readonly OperariosController operariosController = new OperariosController();
        private CajaPropinaDTO? propinaPendiente;
        private int cajaPendiente;
        private bool ocupado;
        public FrmRegistroPropinasOperarios()
        {
            InitializeComponent();
            CargaOperarios();
        }

        private void FrmRegistroPropinasOperarios_Load(object sender, EventArgs e)
        {

        }

        private void CargaOperarios()
        {

            var operarios = operariosController.GetOperariosActivos();

            var operadoresDisponibles = operarios
                            .Select(o => new OperariosDTO
                            {
                                idOperario = o.idOperario,
                                Nombres = o.Nombres,
                                Apellidos = o.Apellidos
                            })
                            .ToList();

            operadoresDisponibles.Insert(0, new OperariosDTO
            {
                idOperario = 0,
                Nombres = "-- Seleccione --",
                Apellidos = ""
            });

            cmbOperario.DataSource = operadoresDisponibles;
            cmbOperario.DisplayMember = "NombreCompleto";
            cmbOperario.ValueMember = "idOperario";
            cmbOperario.SelectedIndex = 0;

        }

        private void txtValor_MouseClick(object sender, MouseEventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        private void txtValor_Enter(object sender, EventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        private async void btnGuardar_Click(object sender, EventArgs e)
        {
            if (ocupado || (propinaPendiente == null && !validaCampos(out _, out _))) return;
            ocupado = true;
            ActualizarControles();
            try
            {
                if (propinaPendiente == null)
                {
                    if (!validaCampos(out var operatorId, out var amount)) return;
                    var active = await comandos.ActivaAsync(System.Threading.CancellationToken.None);
                    if (IsDisposed) return;
                    if (active == null)
                    {
                        MostrarToast("No existe caja abierta para el día de hoy.", Color.FromArgb(220, 53, 69));
                        return;
                    }
                    var summary = await comandos.ResumenAsync(active.idCaja, System.Threading.CancellationToken.None);
                    if (IsDisposed) return;
                    if (summary.Estado != "ABIERTA")
                    {
                        MostrarToast("La caja ya no está abierta. Actualice e intente nuevamente.", Color.FromArgb(220, 53, 69));
                        return;
                    }
                    cajaPendiente = active.idCaja;
                    propinaPendiente = new CajaPropinaDTO
                    {
                        RevisionEsperada = summary.Revision,
                        IdOperario = operatorId,
                        Importe = CajaComandosClient.Dinero(amount),
                        Observaciones = txtObservaciones.Text.Trim()
                    };
                }

                var command = propinaPendiente ?? throw new IOException("No hay una propina pendiente para confirmar.");
                await comandos.PropinaAsync(cajaPendiente, command, System.Threading.CancellationToken.None);
                if (IsDisposed) return;
                propinaPendiente = null;
                cajaPendiente = 0;
                limpiacampos();
                MostrarToast("Propina QR registrada como transferencia.", Color.FromArgb(40, 167, 69));
            }
            catch (CajaHttpException error)
            {
                if (error.EscrituraRechazada)
                {
                    propinaPendiente = null;
                    cajaPendiente = 0;
                }
                if (!IsDisposed) MostrarToast(error.Message, Color.FromArgb(220, 53, 69));
            }
            catch (Exception error) when (error is IOException || error is HttpRequestException || error is OperationCanceledException || error is UnauthorizedAccessException)
            {
                if (!IsDisposed) MostrarToast("Resultado incierto. Pulse Guardar para consultar o reintentar la misma propina.", Color.FromArgb(220, 150, 0));
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed) ActualizarControles();
            }
        }

        private void ActualizarControles()
        {
            cmbOperario.Enabled = txtValor.Enabled = txtObservaciones.Enabled = !ocupado && propinaPendiente == null;
            btnGuardar.Enabled = !ocupado;
            btnGuardar.Text = propinaPendiente == null ? "Guardar" : "Consultar / reintentar";
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            if (ocupado || propinaPendiente != null)
            {
                MostrarToast("Confirme el resultado de la propina antes de cerrar.", Color.FromArgb(220, 150, 0));
                return;
            }
            limpiacampos();
            this.Close();
        }

        private void limpiacampos()
        {
            txtObservaciones.Text = string.Empty;
            txtValor.Text = string.Empty;
            cmbOperario.SelectedIndex = 0;
        }


        private bool validaCampos(out int operatorId, out decimal amount)
        {
            operatorId = 0;
            amount = 0;
            if (cmbOperario.SelectedItem is not OperariosDTO operario || operario.idOperario <= 0)
            {
                MostrarToast("Seleccione un operador.", Color.FromArgb(220, 53, 69));
                return false;
            }
            if (!decimal.TryParse(txtValor.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
                || amount <= 0 || decimal.Round(amount, 2) != amount)
            {
                MostrarToast("Ingrese un valor de propina válido.", Color.FromArgb(220, 53, 69));
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtObservaciones.Text))
            {
                MostrarToast("Ingrese una descripción para la propina.", Color.FromArgb(220, 53, 69));
                return false;
            }
            operatorId = operario.idOperario;
            return true;
        }

        private void MostrarToast(string mensaje, Color color)
        {
            Panel toast = new Panel();
            toast.Size = new Size(300, 50);
            toast.BackColor = color;
            toast.Left = this.Width - 320;
            toast.Top = 20;

            Label lbl = new Label();
            lbl.Text = mensaje;
            lbl.ForeColor = Color.White;
            lbl.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lbl.AutoSize = false;
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleCenter;

            toast.Controls.Add(lbl);
            this.Controls.Add(toast);
            toast.BringToFront();

            Timer timer = new Timer();
            timer.Interval = 3000;
            timer.Tick += (s, e) =>
            {
                this.Controls.Remove(toast);
                timer.Stop();
            };
            timer.Start();
        }

        private void txtValor_KeyDown(object sender, KeyEventArgs e)
        {
            // Detecta Ctrl+V (pegar)
            if (e.Control && e.KeyCode == Keys.V)
            {
                e.SuppressKeyPress = true; // Bloquea el pegado
            }
        }

        private void txtValor_KeyPress(object sender, KeyPressEventArgs e)
        {
            TextBox tb = sender as TextBox;

            // Permitir teclas de control (backspace, delete, tab, etc.)
            if (char.IsControl(e.KeyChar))
                return;

            // Permitir solo dígitos
            if (char.IsDigit(e.KeyChar))
                return;

            // Permitir un solo punto decimal
            if (e.KeyChar == '.' && !tb.Text.Contains("."))
                return;

            // Si llega aquí, se bloquea la tecla
            e.Handled = true;
        }

    }
}
