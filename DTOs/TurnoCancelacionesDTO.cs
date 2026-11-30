using System;
using System.Collections.Generic;

namespace CarWash.DTOs
{
    public class TurnoCancelacionDTO
    {
        public long Id { get; set; }
        public int IdTurno { get; set; }
        public string NumeroTurno { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public List<TurnoCancelacionServicioDTO> Servicios { get; set; } = new List<TurnoCancelacionServicioDTO>();
        public decimal SaldoPendienteAnulado { get; set; }
        public DateTimeOffset FechaHoraCancelacionUtc { get; set; }
    }

    public class TurnoCancelacionServicioDTO
    {
        public long IdTurnoServicio { get; set; }
        public int IdServicio { get; set; }
        public string NombreServicio { get; set; } = string.Empty;
    }

    public class TurnoCancelacionesPaginaDTO
    {
        public long Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<TurnoCancelacionDTO> Items { get; set; } = new List<TurnoCancelacionDTO>();
    }
}
