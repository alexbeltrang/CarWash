using System;
using System.Collections.Generic;

namespace CarWash.DTOs
{
    public sealed class OperarioAdministracionCatalogoDTO
    {
        public List<OperarioAdministracionDTO> Operarios { get; set; } = new List<OperarioAdministracionDTO>();
    }

    public sealed class OperarioAdministracionDTO
    {
        public int IdOperario { get; set; }
        public string? Nombres { get; set; }
        public string? Apellidos { get; set; }
        public string? Email { get; set; }
        public string? Celular { get; set; }
        public bool IsDelete { get; set; }
        public List<OperarioComisionAdministracionDTO> Comisiones { get; set; } = new List<OperarioComisionAdministracionDTO>();
        public string Texto => (Apellidos + ", " + Nombres).Trim(' ', ',') + (IsDelete ? " (Inactivo)" : "");
    }

    public sealed class GuardarOperarioAdministracionDTO
    {
        public string? Nombres { get; set; }
        public string? Apellidos { get; set; }
        public string? Email { get; set; }
        public string? Celular { get; set; }
        public bool IsDelete { get; set; }
        public List<OperarioComisionAdministracionDTO> Comisiones { get; set; } = new List<OperarioComisionAdministracionDTO>();
    }

    public sealed class OperarioComisionAdministracionDTO
    {
        public int? IdOperarioComision { get; set; }
        public int DiaSemana { get; set; }
        public decimal Porcentaje { get; set; }
    }
}
