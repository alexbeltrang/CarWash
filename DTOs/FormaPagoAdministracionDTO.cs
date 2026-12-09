namespace CarWash.DTOs
{
    public sealed class FormaPagoAdministracionDTO
    {
        public int IdFormaPago { get; set; }
        public string? Nombre { get; set; }
    }

    public sealed class GuardarFormaPagoAdministracionDTO
    {
        public string Nombre { get; set; } = string.Empty;
    }
}
