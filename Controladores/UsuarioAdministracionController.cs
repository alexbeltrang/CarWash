using CarWash.DTOs;
using CarWash.Utilidades;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CarWash.Controladores
{
    public sealed class UsuarioAdministracionController
    {
        private const string RutaAdministracion = "api/Usuarios/Administracion";
        private static readonly HttpClient HttpClient = new HttpClient(
            new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        private static readonly string ApiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];

        static UsuarioAdministracionController()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
        }

        public async Task<UsuarioAdministracionCatalogoDTO> ObtenerAsync(CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            var body = await EnviarAsync(HttpMethod.Get, RutaAdministracion, null, cancellationToken);

            try
            {
                var catalogo = JsonConvert.DeserializeObject<UsuarioAdministracionCatalogoDTO>(body);
                if (catalogo?.Usuarios == null || catalogo.Perfiles == null)
                    throw new IOException("El API no devolvió el catálogo de usuarios y perfiles.");

                foreach (var usuario in catalogo.Usuarios)
                    usuario.UserName = DescifrarNombreUsuario(usuario.UserName);
                return catalogo;
            }
            catch (JsonException error)
            {
                throw new IOException("La respuesta del catálogo de usuarios no es válida.", error);
            }
        }

        public async Task<UsuarioAdministracionDTO> GuardarAsync(
            int? idUsuario,
            GuardarUsuarioAdministracionDTO usuario,
            CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            if (usuario == null)
                throw new ArgumentNullException(nameof(usuario));

            var request = new GuardarUsuarioAdministracionDTO
            {
                UserName = Cifrar(usuario.UserName),
                Password = string.IsNullOrWhiteSpace(usuario.Password) ? null : Cifrar(usuario.Password),
                Nombres = usuario.Nombres,
                Apellidos = usuario.Apellidos,
                DisplayName = usuario.DisplayName,
                Email = usuario.Email,
                PerfilId = usuario.PerfilId,
                IsDelete = usuario.IsDelete
            };
            var method = idUsuario.HasValue ? HttpMethod.Put : HttpMethod.Post;
            var path = idUsuario.HasValue
                ? RutaAdministracion + "/" + idUsuario.Value
                : RutaAdministracion;
            var body = await EnviarAsync(method, path, request, cancellationToken);

            try
            {
                var saved = JsonConvert.DeserializeObject<UsuarioAdministracionDTO>(body)
                    ?? throw new IOException("El API no devolvió el usuario guardado.");
                saved.UserName = DescifrarNombreUsuario(saved.UserName);
                return saved;
            }
            catch (JsonException error)
            {
                throw new IOException("La respuesta del usuario guardado no es válida.", error);
            }
        }

        public async Task DesactivarAsync(int idUsuario, CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            await EnviarAsync(
                HttpMethod.Delete,
                RutaAdministracion + "/" + idUsuario,
                null,
                cancellationToken);
        }

        private static void VerificarAdministrador()
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar usuarios.");
        }

        private static string Cifrar(string value)
        {
            try
            {
                return FunctionsEncrip.Cifrado(1, value);
            }
            catch (CryptographicException error)
            {
                throw new IOException("No se pudo preparar la credencial del usuario.", error);
            }
        }

        private static string DescifrarNombreUsuario(string? value)
        {
            if (string.IsNullOrEmpty(value))
                throw new IOException("El API devolvió un nombre de usuario vacío.");
            try
            {
                return FunctionsEncrip.Cifrado(2, value);
            }
            catch (Exception error) when (error is FormatException or CryptographicException or ArgumentException)
            {
                throw new IOException("El API devolvió un nombre de usuario ilegible.", error);
            }
        }

        private static async Task<string> EnviarAsync(
            HttpMethod method,
            string path,
            object? data,
            CancellationToken cancellationToken)
        {
            var baseUrl = (ApiBaseUrl ?? string.Empty).TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new IOException("No está configurada la dirección del API.");

            using (var request = new HttpRequestMessage(method, baseUrl + "/" + path))
            {
                clsConnection.AddSessionCredential(request);
                if (data != null)
                    request.Content = new StringContent(
                        JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");

                using (var response = await HttpClient.SendAsync(request, cancellationToken))
                {
                    var body = await response.Content.ReadAsStringAsync();
                    if (body.Length > 2_097_152)
                        throw new IOException("La respuesta de usuarios es demasiado grande.");
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, baseUrl, false);
                        throw new UnauthorizedAccessException("La sesión venció. Inicie sesión nuevamente.");
                    }
                    if (response.StatusCode == HttpStatusCode.Forbidden)
                        throw new UnauthorizedAccessException("Solo administradores pueden administrar usuarios.");
                    if (!response.IsSuccessStatusCode)
                    {
                        var detail = LeerError(body) ?? (method == HttpMethod.Get
                            ? "No se pudieron cargar los usuarios."
                            : "No se pudo guardar el usuario. Revise sus datos e intente nuevamente.");
                        throw new IOException($"HTTP {(int)response.StatusCode} ({response.StatusCode}): {detail}");
                    }
                    return body;
                }
            }
        }

        private static string? LeerError(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return null;
            try
            {
                var json = JToken.Parse(body);
                if (json.Type == JTokenType.String)
                    return json.Value<string>();
                var objeto = json as JObject;
                var detail = objeto?["detail"]?.Value<string>();
                var title = objeto?["title"]?.Value<string>();
                var message = objeto?["message"]?.Value<string>();
                return detail ?? title ?? message;
            }
            catch (JsonReaderException)
            {
                return null;
            }
        }
    }
}
