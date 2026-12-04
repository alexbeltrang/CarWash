using CarWash.DTOs;
using CarWash.Entidades;
using CarWash.Utilidades;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.Controladores
{
    public class ServiciosController
    {
        private static readonly HttpClient _httpClient;
        private static readonly HttpClient _adminHttpClient = new HttpClient(
            new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly string _apiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];
        static ServiciosController()
        {
            // Habilitar TLS 1.2 y TLS 1.3 requeridos para HTTPS en .NET Framework
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;

            // Ignorar validación del certificado SSL en entornos de desarrollo
            bool ignorarSSL;
            if (bool.TryParse(ConfigurationManager.AppSettings["ApiIgnorarSSL"], out ignorarSSL) && ignorarSSL)
            {
                ServicePointManager.ServerCertificateValidationCallback =
                    (sender, cert, chain, errors) => true;
            }

            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        public List<ServicioComboDTO> CargarListaCompletaServicios()
        {
            try
            {
                var response = _httpClient
                    .GetAsync($"{_apiBaseUrl}/api/Servicios/GetListaCompletaServicios")
                    .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<ServicioComboDTO>>(json);

                return apiResponse ?? new List<ServicioComboDTO>();
            }
            catch (Exception)
            {
                return new List<ServicioComboDTO>();
            }
        }

        public List<ServicioListaDTO> ServiciosPorTurno(int idTurno)
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Servicios/ServiciosPorTurno?idTurno={idTurno}")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<ServicioListaDTO   >>(json);

                return apiResponse;
            }
            catch (Exception)
            {
                return new List<ServicioListaDTO>();
            }
        }

        public async Task<ServicioAdministracionCatalogoDTO> ObtenerAdministracionAsync(
            System.Threading.CancellationToken cancellationToken)
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar servicios.");

            var response = await SendAdministracionAsync(
                HttpMethod.Get, "api/Servicios/Administracion", null, cancellationToken);
            try
            {
                return JsonConvert.DeserializeObject<ServicioAdministracionCatalogoDTO>(response)
                    ?? throw new IOException("Respuesta de servicios no válida.");
            }
            catch (JsonException)
            {
                throw new IOException("Respuesta de servicios no válida.");
            }
        }

        public async Task<List<TipoVehiculoAdministracionDTO>> ObtenerTiposAdministracionAsync(
            System.Threading.CancellationToken cancellationToken)
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar servicios.");

            var response = await SendAdministracionAsync(
                HttpMethod.Get, "api/TipoVehiculo/GetAll", null, cancellationToken);
            try
            {
                return JsonConvert.DeserializeObject<List<TipoVehiculoAdministracionDTO>>(response)
                    ?? throw new IOException("Respuesta de tipos de vehículo no válida.");
            }
            catch (JsonException)
            {
                throw new IOException("Respuesta de tipos de vehículo no válida.");
            }
        }

        public async Task<ServicioAdministracionDTO> GuardarAdministracionAsync(
            int? idServicio,
            GuardarServicioAdministracionDTO servicio,
            System.Threading.CancellationToken cancellationToken)
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar servicios.");

            var method = idServicio.HasValue ? HttpMethod.Put : HttpMethod.Post;
            var path = idServicio.HasValue
                ? "api/Servicios/Administracion/" + idServicio.Value
                : "api/Servicios/Administracion";
            var response = await SendAdministracionAsync(method, path, servicio, cancellationToken);
            try
            {
                return JsonConvert.DeserializeObject<ServicioAdministracionDTO>(response)
                    ?? throw new IOException("Respuesta de servicios no válida.");
            }
            catch (JsonException)
            {
                throw new IOException("Respuesta de servicios no válida.");
            }
        }

        private async Task<string> SendAdministracionAsync(
            HttpMethod method,
            string path,
            object? data,
            System.Threading.CancellationToken cancellationToken)
        {
            var baseUrl = (_apiBaseUrl ?? string.Empty).TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new IOException("No está configurada la dirección del API.");

            using (var request = new HttpRequestMessage(method, baseUrl + "/" + path))
            {
                clsConnection.AddSessionCredential(request);
                if (data != null)
                    request.Content = new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");

                using (var response = await _adminHttpClient.SendAsync(request, cancellationToken))
                {
                    var body = await response.Content.ReadAsStringAsync();
                    if (body.Length > 2_097_152)
                        throw new IOException("Respuesta de servicios demasiado grande.");
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, baseUrl, false);
                        throw new UnauthorizedAccessException("La sesión venció. Inicie sesión nuevamente.");
                    }
                    if (response.StatusCode == HttpStatusCode.Forbidden)
                        throw new UnauthorizedAccessException("Solo administradores pueden administrar servicios.");
                    if (!response.IsSuccessStatusCode)
                        throw new IOException(LeerErrorServicio(body)
                            ?? (method == HttpMethod.Get
                                ? "No se pudieron cargar los datos de servicios."
                                : "No se pudieron guardar los servicios. Intente nuevamente."));
                    return body;
                }
            }
        }

        private static string? LeerErrorServicio(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return null;
            try { return JObject.Parse(body).Value<string>("title"); }
            catch (JsonReaderException) { return null; }
        }
    }
}
