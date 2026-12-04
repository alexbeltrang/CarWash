using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.DTOs
{
    public class ServicioNominaDTO
    {
        public int IdTurno { get; set; }
        public int IdOperario { get; set; }
        public DateTime FechaHoraIngreso { get; set; }
        public decimal ValorServicio { get; set; }
        public decimal PorcentajeComision { get; set; }
        public DateTime Fecha => FechaHoraIngreso;
    }

}
