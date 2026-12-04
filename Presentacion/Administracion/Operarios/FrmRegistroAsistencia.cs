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
    public partial class FrmRegistroAsistencia : CarWash.Presentacion.FormularioConTema
    {
        OperariosController operariosController = new OperariosController();
        AsistenciaOperarioController asistenciaOperarioController = new AsistenciaOperarioController();
        public FrmRegistroAsistencia()
        {
            InitializeComponent();
        }
        private void FrmRegistroAsistencia_Load(object sender, EventArgs e)
        {
            CargarOperarios();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!(cmbOperario.SelectedItem is OperariosDTO operario) || operario.idOperario <= 0)
            {
                MessageBox.Show(this, "Seleccione un operario antes de registrar la asistencia.",
                    "Operario requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbOperario.Focus();
                return;
            }

            bool asistio = rbAsistio.Checked;
            bool autorizado = rbFaltaAutorizada.Checked;

            try
            {
                var idAsistencia = asistenciaOperarioController.RegistrarAsistenciaOperario(new AsistenciaOperario
                {
                    idOperario = operario.idOperario,
                    Fecha = dtpFecha.Value.Date,
                    Asistio = asistio,
                    Autorizado = autorizado,
                    Observacion = txtObservacion.Text.Trim()
                });
                if (idAsistencia <= 0)
                    throw new InvalidOperationException("El servidor no confirmó el registro de asistencia.");

                MessageBox.Show(this, "Asistencia registrada correctamente", "Registro de asistencia",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                limpiaCampos();
            }
            catch (Exception error) when (error is System.Net.Http.HttpRequestException
                || error is Newtonsoft.Json.JsonException
                || error is InvalidOperationException
                || error is TaskCanceledException)
            {
                MessageBox.Show(this, "No se pudo registrar la asistencia: " + error.Message,
                    "Error al registrar asistencia", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        public void CargarOperarios()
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

        public void limpiaCampos()
        {
            cmbOperario.SelectedIndex = -1;
            dtpFecha.Value = DateTime.Now;
            rbAsistio.Checked = false;
            rbFaltaAutorizada.Checked = false;
            txtObservacion.Clear();
        }


    }
}
