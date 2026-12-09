namespace CarWash.DTOs
{
    public sealed class TipoVehiculoAdministracionDTO
    {
        public int IdTipoVehiculo { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool IsDelete { get; set; }

        public string Estado => IsDelete ? "Inactivo" : "Activo";
    }

    public sealed class GuardarTipoVehiculoAdministracionDTO
    {
        public string Nombre { get; set; } = string.Empty;
        public bool IsDelete { get; set; }
    }
}
