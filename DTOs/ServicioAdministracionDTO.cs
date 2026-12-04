using System.Collections.Generic;

namespace CarWash.DTOs
{
    public sealed class ServicioAdministracionCatalogoDTO
    {
        public List<ServicioAdministracionDTO> Servicios { get; set; } = new List<ServicioAdministracionDTO>();
        public List<TipoVehiculoAdministracionDTO> TiposVehiculo { get; set; } = new List<TipoVehiculoAdministracionDTO>();
    }

    public sealed class ServicioAdministracionDTO
    {
        public int IdServicio { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool IsDelete { get; set; }
        public List<PrecioServicioVehiculoAdministracionDTO> Precios { get; set; } = new List<PrecioServicioVehiculoAdministracionDTO>();
    }

    public sealed class TipoVehiculoAdministracionDTO
    {
        public int IdTipoVehiculo { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool IsDelete { get; set; }
    }

    public sealed class PrecioServicioVehiculoAdministracionDTO
    {
        public int IdTipoVehiculo { get; set; }
        public string NombreTipoVehiculo { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public decimal PrecioBaseComision { get; set; }
    }

    public sealed class GuardarServicioAdministracionDTO
    {
        public string Nombre { get; set; } = string.Empty;
        public bool IsDelete { get; set; }
        public List<PrecioServicioVehiculoRequestDTO> Precios { get; set; } = new List<PrecioServicioVehiculoRequestDTO>();
    }

    public sealed class PrecioServicioVehiculoRequestDTO
    {
        public int IdTipoVehiculo { get; set; }
        public decimal Precio { get; set; }
        public decimal PrecioBaseComision { get; set; }
    }
}
