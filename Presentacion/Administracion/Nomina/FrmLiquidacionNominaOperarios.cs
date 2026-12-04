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

namespace CarWash.Presentacion.Administracion.Nomina
{
    public partial class FrmLiquidacionNominaOperarios : CarWash.Presentacion.FormularioConTema
    {
        OperariosController operariosController = new OperariosController();
        OperarioComisionesController operarioComisionesController = new OperarioComisionesController();
        TurnosController turnosController = new TurnosController();

        private HashSet<DateTime> festivos = new HashSet<DateTime>();
        private List<LiquidacionResultadoDTO> resultadoTodos = new List<LiquidacionResultadoDTO>();
        private bool aplicarAjusteInasistenciaGuardado;
        private decimal porcentajeInasistenciaGuardado;

        public FrmLiquidacionNominaOperarios()
        {
            InitializeComponent();
            btnGuardarConfiguracionNomina.Click += btnGuardarConfiguracionNomina_Click;
        }

        private void FrmLiquidacionNominaOperarios_Load(object sender, EventArgs e)
        {
            try
            {
                DatabaseHelper.InicializarConfiguracionNomina();
                aplicarAjusteInasistenciaGuardado = DatabaseHelper.ObtenerAplicarAjusteInasistencia();
                porcentajeInasistenciaGuardado = DatabaseHelper.ObtenerPorcentajeInasistenciaNoAutorizada();
                chkAplicarAjusteInasistencia.Checked = aplicarAjusteInasistenciaGuardado;
                nudPorcentajeInasistencia.Value = porcentajeInasistenciaGuardado;
                nudPorcentajeInasistencia.Enabled = chkAplicarAjusteInasistencia.Checked;
                CargarOperarios();

                chkAplicarAjusteInasistencia.CheckedChanged += ConfiguracionLiquidacionCambiada;
                nudPorcentajeInasistencia.ValueChanged += ConfiguracionLiquidacionCambiada;
                dtpFechaInicial.ValueChanged += PrevisualizacionCambiada;
                dtpFechaFinal.ValueChanged += PrevisualizacionCambiada;
                cmbOperario.SelectedIndexChanged += PrevisualizacionCambiada;
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "Error al cargar la configuración de nómina",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCalcular_Click(object sender, EventArgs e)
        {
            if (ConfiguracionLiquidacionTieneCambios())
            {
                try
                {
                    PersistirConfiguracionNomina();
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "No se pudo guardar la configuración de nómina",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            if (dtpFechaInicial.Value.Date > dtpFechaFinal.Value.Date)
            {
                MessageBox.Show("La fecha inicial no puede ser posterior a la fecha final.", "Fechas inválidas",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            resultadoTodos.Clear();
            dtgNominaEmpleados.DataSource = null;
            btnLiquidar.Enabled = false;

            try
            {
                festivos = ObtenerFestivos(dtpFechaInicial.Value.Date, dtpFechaFinal.Value.Date);
                if (cmbOperario.SelectedIndex == 0)
                {
                    resultadoTodos = LiquidarTodos(dtpFechaInicial.Value.Date, dtpFechaFinal.Value.Date);
                }
                else
                {
                    var resultado = LiquidarOperario((int)cmbOperario.SelectedValue,
                        dtpFechaInicial.Value.Date, dtpFechaFinal.Value.Date, festivos);
                    if (resultado.IdOperario != 0)
                        resultadoTodos.Add(resultado);
                }

                if (resultadoTodos.Count == 0)
                {
                    MessageBox.Show("No se encontraron servicios pendientes de pago para el rango indicado.",
                        "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                dtgNominaEmpleados.DataSource = resultadoTodos;
                FormateaDatagrid();
                btnLiquidar.Enabled = true;
            }
            catch (Exception error)
            {
                resultadoTodos.Clear();
                dtgNominaEmpleados.DataSource = null;
                MessageBox.Show(error.Message, "No se pudo calcular la nómina",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormateaDatagrid()
        {
            dtgNominaEmpleados.Columns["Comision"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgNominaEmpleados.Columns["TotalServicios"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgNominaEmpleados.Columns["TotalFacturado"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgNominaEmpleados.Columns[nameof(LiquidacionResultadoDTO.PorcentajeAplicado)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgNominaEmpleados.Columns["Vales"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dtgNominaEmpleados.Columns["TotalPagar"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dtgNominaEmpleados.Columns["Comision"].DefaultCellStyle.Format = "$ #,##0";
            dtgNominaEmpleados.Columns["TotalFacturado"].DefaultCellStyle.Format = "$ #,##0";
            dtgNominaEmpleados.Columns[nameof(LiquidacionResultadoDTO.PorcentajeAplicado)].DefaultCellStyle.Format = "0.##'%'";
            dtgNominaEmpleados.Columns["Vales"].DefaultCellStyle.Format = "$ #,##0";
            dtgNominaEmpleados.Columns["TotalPagar"].DefaultCellStyle.Format = "$ #,##0";

            dtgNominaEmpleados.Columns["IdOperario"].Visible = false;
            if (dtgNominaEmpleados.Columns.Contains(nameof(LiquidacionResultadoDTO.IdTurnos)))
                dtgNominaEmpleados.Columns[nameof(LiquidacionResultadoDTO.IdTurnos)].Visible = false;
            dtgNominaEmpleados.Columns["NombreOperario"].HeaderText = "Operario";
            dtgNominaEmpleados.Columns["TotalServicios"].HeaderText = "Total Servicios";
            dtgNominaEmpleados.Columns["TotalFacturado"].HeaderText = "Base Comisión";
            dtgNominaEmpleados.Columns[nameof(LiquidacionResultadoDTO.PorcentajeAplicado)].HeaderText = "Porcentaje aplicado";
            dtgNominaEmpleados.Columns[nameof(LiquidacionResultadoDTO.PorcentajeAplicado)].DisplayIndex =
                dtgNominaEmpleados.Columns["TotalFacturado"].DisplayIndex + 1;
            dtgNominaEmpleados.Columns["Comision"].HeaderText = "Valor Comisión";
            dtgNominaEmpleados.Columns["Vales"].HeaderText = "Total Vales";
            dtgNominaEmpleados.Columns["TotalPagar"].HeaderText = "Total a Pagar";
            dtgNominaEmpleados.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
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

        private bool ConfiguracionLiquidacionTieneCambios()
        {
            return chkAplicarAjusteInasistencia.Checked != aplicarAjusteInasistenciaGuardado
                || nudPorcentajeInasistencia.Value != porcentajeInasistenciaGuardado;
        }

        private void ConfiguracionLiquidacionCambiada(object sender, EventArgs e)
        {
            nudPorcentajeInasistencia.Enabled = chkAplicarAjusteInasistencia.Checked;
            PrevisualizacionCambiada(sender, e);
        }

        private void PrevisualizacionCambiada(object sender, EventArgs e)
        {
            resultadoTodos.Clear();
            dtgNominaEmpleados.DataSource = null;
            btnLiquidar.Enabled = false;
        }

        private void btnGuardarConfiguracionNomina_Click(object sender, EventArgs e)
        {
            try
            {
                PersistirConfiguracionNomina();
                MessageBox.Show("La configuración de nómina fue guardada.", "Configuración guardada",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "No se pudo guardar la configuración",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PersistirConfiguracionNomina()
        {
            DatabaseHelper.GuardarConfiguracionNomina(
                chkAplicarAjusteInasistencia.Checked,
                nudPorcentajeInasistencia.Value);
            aplicarAjusteInasistenciaGuardado = chkAplicarAjusteInasistencia.Checked;
            porcentajeInasistenciaGuardado = nudPorcentajeInasistencia.Value;
        }

        private decimal ObtenerVales(int idOperario, DateTime fi, DateTime ff)
        {
            var fechaRegistro = ExpresionFechaSqlite("FechaRegsitro");
            string sql = $@"SELECT IFNULL(SUM(Valor),0)
                           FROM ValesOperarios
                           WHERE idOperario = ? 
                           AND {fechaRegistro} BETWEEN date(?) AND date(?)";

            return DatabaseQueryLDB.ExecuteScalar<decimal>(sql, idOperario, fi.ToString("yyyy-MM-dd"), ff.ToString("yyyy-MM-dd"));
        }

        private static string ExpresionFechaSqlite(string columna)
        {
            return $@"CASE
                WHEN typeof({columna}) IN ('integer', 'real')
                    OR (typeof({columna}) = 'text'
                        AND length(trim({columna})) >= 15
                        AND trim({columna}) NOT GLOB '*[^0-9]*')
                THEN date(CAST({columna} AS INTEGER) / 10000000 - 62135596800, 'unixepoch')
                ELSE date({columna})
            END";
        }

        private static DateTime LunesDeSemana(DateTime fecha)
        {
            return fecha.Date.AddDays(-(((int)fecha.DayOfWeek + 6) % 7));
        }

        private bool DebeAplicarPorcentajeFijoEnSemana(int idOperario, DateTime lunes)
        {
            DateTime domingoSiguiente = lunes.AddDays(7);
            var fechaAsistencia = ExpresionFechaSqlite("Fecha");
            string sql = $@"
                SELECT CASE
                    WHEN COUNT(DISTINCT {fechaAsistencia}) < 7 THEN 1
                    WHEN COALESCE(SUM(CASE WHEN Asistio = 0 AND Autorizado = 0 THEN 1 ELSE 0 END), 0) > 0 THEN 1
                    ELSE 0
                END
                FROM AsistenciaOperario
                WHERE idOperario = ?
                    AND {fechaAsistencia} >= date(?)
                    AND {fechaAsistencia} < date(?)";

            return DatabaseQueryLDB.ExecuteScalar<int>(
                sql, idOperario, lunes.ToString("yyyy-MM-dd"), domingoSiguiente.ToString("yyyy-MM-dd")) > 0;
        }

        public LiquidacionResultadoDTO LiquidarOperario(int idOperario, DateTime fechaInicial, DateTime fechaFinal, HashSet<DateTime> festivos)
        {
            var servicios = turnosController.PendientesNomina(idOperario, fechaInicial, fechaFinal);
            if (servicios.Count == 0)
                return new LiquidacionResultadoDTO();

            var semanasConFalta = new HashSet<DateTime>();
            if (aplicarAjusteInasistenciaGuardado)
            {
                for (var lunes = LunesDeSemana(fechaInicial); lunes <= LunesDeSemana(fechaFinal); lunes = lunes.AddDays(7))
                {
                    if (DebeAplicarPorcentajeFijoEnSemana(idOperario, lunes))
                        semanasConFalta.Add(lunes);
                }
            }

            decimal totalFacturado = 0;
            decimal comision = 0;
            foreach (var servicio in servicios)
            {
                if (servicio.PorcentajeComision <= 0 || servicio.PorcentajeComision > 100)
                    throw new InvalidOperationException(
                        $"El turno {servicio.IdTurno} no tiene un porcentaje de comisión válido.");

                var tieneFaltaEnSemana = aplicarAjusteInasistenciaGuardado
                    && semanasConFalta.Contains(LunesDeSemana(servicio.Fecha));
                var porcentaje = tieneFaltaEnSemana
                    ? porcentajeInasistenciaGuardado
                    : festivos.Contains(servicio.Fecha.Date)
                        ? 40m
                        : servicio.PorcentajeComision;

                totalFacturado += servicio.ValorServicio;
                comision += servicio.ValorServicio * porcentaje / 100m;
            }

            var vales = ObtenerVales(idOperario, fechaInicial, fechaFinal);
            return new LiquidacionResultadoDTO
            {
                IdOperario = idOperario,
                TotalServicios = servicios.Count,
                TotalFacturado = totalFacturado,
                PorcentajeAplicado = totalFacturado == 0 ? 0 : comision / totalFacturado * 100m,
                Comision = comision,
                Vales = vales,
                TotalPagar = comision - vales,
                NombreOperario = DatabaseQueryLDB.ExecuteScalar<string>(
                    "SELECT COALESCE(Nombres,'') || ' ' || COALESCE(Apellidos,'') FROM Operarios WHERE idOperario = ?",
                    idOperario),
                IdTurnos = servicios.Select(servicio => servicio.IdTurno).ToList()
            };
        }

        public List<LiquidacionResultadoDTO> LiquidarTodos(DateTime fechaInicial, DateTime fechaFinal)
        {
            var fechaServicio = ExpresionFechaSqlite("turno.FechaHoraIngreso");
            string sql = $@"
                SELECT DISTINCT operario.idOperario AS IdOperario,
                    COALESCE(operario.Nombres, '') || ' ' || COALESCE(operario.Apellidos, '') AS Nombre
                FROM Operarios operario
                INNER JOIN Turnos turno ON turno.idOperario = operario.idOperario
                WHERE turno.PagadoNomina = 0
                    AND {fechaServicio} BETWEEN date(?) AND date(?)";
            var operarios = DatabaseQueryLDB.ExecuteList<OperarioSimpleDTO>(
                sql, fechaInicial.ToString("yyyy-MM-dd"), fechaFinal.ToString("yyyy-MM-dd"));

            List<LiquidacionResultadoDTO> resultado = new List<LiquidacionResultadoDTO>();

            foreach (var idOperario in operarios)
            {
                var liquidacion = LiquidarOperario(idOperario.IdOperario, fechaInicial, fechaFinal, festivos);
                if (liquidacion.IdOperario != 0)
                {
                    resultado.Add(liquidacion);
                }
            }

            return resultado;
        }

        public HashSet<DateTime> ObtenerFestivos(DateTime fechaInicial, DateTime fechaFinal)
        {
            var fechaFestivo = ExpresionFechaSqlite("Fecha");
            string sql = $@" SELECT Fecha
                            FROM Festivos
                            WHERE {fechaFestivo} BETWEEN date(?) AND date(?)";

            var lista = DatabaseQueryLDB.ExecuteList<DateTime>(sql, fechaInicial.ToString("yyyy-MM-dd"), fechaFinal.ToString("yyyy-MM-dd"));

            return new HashSet<DateTime>(lista.Select(f => f.Date));
        }


        public void GuardarLiquidacion(LiquidacionResultadoDTO r, DateTime fi, DateTime ff)
        {
            GuardarLiquidaciones(new List<LiquidacionResultadoDTO> { r }, fi, ff);
        }

        private void btnLiquidar_Click(object sender, EventArgs e)
        {
            if (resultadoTodos.Count == 0 || ConfiguracionLiquidacionTieneCambios())
                return;

            try
            {
                GuardarLiquidaciones(resultadoTodos, dtpFechaInicial.Value.Date, dtpFechaFinal.Value.Date);
                resultadoTodos.Clear();
                dtgNominaEmpleados.DataSource = null;
                btnLiquidar.Enabled = false;
                MessageBox.Show("La liquidación se guardó y se marcaron como pagados únicamente los turnos incluidos.",
                    "Nómina liquidada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "No se pudo guardar la liquidación",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void GuardarLiquidaciones(
            List<LiquidacionResultadoDTO> liquidaciones,
            DateTime fechaInicial,
            DateTime fechaFinal)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.RunInTransaction(() =>
                {
                    foreach (var liquidacion in liquidaciones)
                    {
                        if (liquidacion.IdTurnos == null || liquidacion.IdTurnos.Count != liquidacion.TotalServicios
                            || liquidacion.IdTurnos.Distinct().Count() != liquidacion.IdTurnos.Count)
                            throw new InvalidOperationException("La lista de turnos de la liquidación no es válida.");

                        conn.Execute(
                            @"INSERT INTO LiquidacionOperario
                                (IdOperario, FechaInicial, FechaFinal, TotalServicios, TotalFacturado,
                                 Comision, Vales, TotalPagado, FechaLiquidacion)
                              VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                            liquidacion.IdOperario, fechaInicial, fechaFinal, liquidacion.TotalServicios,
                            liquidacion.TotalFacturado, liquidacion.Comision, liquidacion.Vales,
                            liquidacion.TotalPagar, DateTime.Now);

                        foreach (var idTurno in liquidacion.IdTurnos)
                        {
                            var actualizados = conn.Execute(
                                "UPDATE Turnos SET PagadoNomina = 1 WHERE IdTurno = ? AND idOperario = ? AND PagadoNomina = 0;",
                                idTurno, liquidacion.IdOperario);
                            if (actualizados != 1)
                                throw new InvalidOperationException(
                                    $"El turno {idTurno} ya fue liquidado o no está disponible. Vuelva a calcular la nómina.");
                        }
                    }
                });
            }
        }
    }
}
