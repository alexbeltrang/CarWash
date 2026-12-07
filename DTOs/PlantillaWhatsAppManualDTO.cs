namespace CarWash.DTOs
{
    public sealed class PlantillaWhatsAppManualDTO
    {
        public string Tipo { get; set; } = string.Empty;
        public string Contenido { get; set; } = string.Empty;
        public bool Activa { get; set; }
    }

    public sealed class GuardarPlantillaWhatsAppManualDTO
    {
        public string Contenido { get; set; } = string.Empty;
        public bool Activa { get; set; }
    }
}
