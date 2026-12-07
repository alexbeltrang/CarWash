namespace CarWash.DTOs
{
    public sealed class UsuarioAdministracionCatalogoDTO
    {
        public System.Collections.Generic.List<UsuarioAdministracionDTO> Usuarios { get; set; }
            = new System.Collections.Generic.List<UsuarioAdministracionDTO>();
        public System.Collections.Generic.List<PerfilAdministracionDTO> Perfiles { get; set; }
            = new System.Collections.Generic.List<PerfilAdministracionDTO>();
    }

    public sealed class UsuarioAdministracionDTO
    {
        public int IdUser { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int PerfilId { get; set; }
        public string NombrePerfil { get; set; } = string.Empty;
        public bool IsDelete { get; set; }
    }

    public sealed class PerfilAdministracionDTO
    {
        public int PerfilId { get; set; }
        public string NombrePerfil { get; set; } = string.Empty;
    }

    public sealed class GuardarUsuarioAdministracionDTO
    {
        public string UserName { get; set; } = string.Empty;
        public string? Password { get; set; }
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int PerfilId { get; set; }
        public bool IsDelete { get; set; }
    }
}
