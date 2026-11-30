using CarWash.Controladores;
using CarWash.Database;
using CarWash.DTOs;
using CarWash.Entidades;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CarWash.Presentacion.Administracion
{
    public partial class FrmRegistroPropinasOperarios : CarWash.Presentacion.FormularioConTema
    {
        RegistroPropinasOperariosController registroPropinasOperariosController = new RegistroPropinasOperariosController();
        CajaDiariaController cajaDiariaController = new CajaDiariaController();
        OperariosController operariosController = new OperariosController();

        CajaDiaria cajaDiaria = new CajaDiaria();
        decimal valorPropinaOperario = 0;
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

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (validaCampos())
            {
                var idoperario = Convert.ToInt32(cmbOperario.SelectedValue);

                registroPropinasOperariosController.RegistrarRegistroPropinas(new RegistroPropinasOperarios
                {
                    idOperario = idoperario,
                    fechaRegistro = DateTime.Now,
                    valorPropina = Convert.ToDecimal(txtValor.Text),
                    observaciones = txtObservaciones.Text,
                    idCaja = cajaDiaria.idCaja,
                    isDelete = false
                });

                valorPropinaOperario = valorPropinaOperario + Convert.ToDecimal(txtValor.Text);
                cajaDiaria.TotalIngresosTransferencias = valorPropinaOperario;

                cajaDiariaController.ActualizarCajaDiaria(cajaDiaria);

                cargaCajaDiaria();
                limpiacampos();
                MostrarToast("Propina registrada correctamente", Color.FromArgb(40, 167, 69));
            }
        }

        private void cargaCajaDiaria()
        {
            cajaDiaria = cajaDiariaController.GetCajaActiva();
            valorPropinaOperario = cajaDiaria.TotalIngresosTransferencias;
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            limpiacampos();
            this.Close();
        }

        private void limpiacampos()
        {
            txtObservaciones.Text = string.Empty;
            txtValor.Text = string.Empty;
            cmbOperario.SelectedIndex = 0;
        }


        private bool validaCampos()
        {
            cargaCajaDiaria();
            if (cmbOperario.SelectedIndex == 0)
            {
                MostrarToast("Seleccione un operador.", Color.FromArgb(220, 53, 69));
                return false;
            }
            else if (string.IsNullOrEmpty(txtValor.Text))
            {
                MostrarToast("Ingrese el valor del vale.", Color.FromArgb(220, 53, 69));
                return false;
            }
            else if (string.IsNullOrEmpty(txtObservaciones.Text))
            {
                MostrarToast("Ingrese Descripción para el vale.", Color.FromArgb(220, 53, 69));
                return false;
            }
            else if (cajaDiaria == null)
            {
                MostrarToast("No existe caja abierta para el día de hoy.", Color.FromArgb(220, 53, 69));
                return false;
            }
            else
            {
                return true;
            }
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
