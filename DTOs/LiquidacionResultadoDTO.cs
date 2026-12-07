using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.DTOs
{
    public class LiquidacionResultadoDTO
    {
        public int IdOperario { get; set; }
        public int? IdLiquidacionOperario { get; set; }
        public string NombreOperario { get; set; } = string.Empty;
        public DateTime FechaInicial { get; set; }
        public DateTime FechaFinal { get; set; }
        public DateTime? FechaLiquidacion { get; set; }
        public int TotalServicios { get; set; }
        public decimal TotalFacturado { get; set; }
        public decimal PorcentajeAplicado { get; set; }
        public decimal Comision { get; set; }
        public decimal Vales { get; set; }
        public decimal TotalPagar { get; set; }
        public List<int> IdTurnos { get; set; } = new List<int>();
        public List<DetalleServicioLiquidacionDTO> DetalleServicios { get; set; } = new List<DetalleServicioLiquidacionDTO>();
        public bool? AjusteInasistenciaAplicado { get; set; }
        public decimal? PorcentajeInasistenciaAplicado { get; set; }
        public bool DetalleCompleto { get; set; }
        public string DisponibilidadDetalle { get; set; } = string.Empty;
    }

    public class DetalleServicioLiquidacionDTO
    {
        public int IdTurno { get; set; }
        public DateTime FechaServicio { get; set; }
        public decimal BaseComision { get; set; }
        public decimal PorcentajeTurno { get; set; }
        public decimal PorcentajeAplicado { get; set; }
        public decimal Comision { get; set; }
        public string ReglaAplicada { get; set; } = string.Empty;
    }
}
