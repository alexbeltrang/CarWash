using CarWash.DTOs;
using CarWash.Utilidades;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CarWash.Controladores
{
    public sealed class TipoVehiculoAdministracionController
    {
        private const string RutaAdministracion = "api/TipoVehiculo/Administracion";
        private static readonly HttpClient HttpClient = new HttpClient(
            new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        private static readonly string ApiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];

        static TipoVehiculoAdministracionController()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
        }

        public async Task<List<TipoVehiculoAdministracionDTO>> ObtenerAsync(CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            var body = await EnviarAsync(HttpMethod.Get, RutaAdministracion, null, cancellationToken);
            try
            {
                return JsonConvert.DeserializeObject<List<TipoVehiculoAdministracionDTO>>(body)
                    ?? throw new IOException("El API no devolvió la lista de tipos de vehículo.");
            }
            catch (JsonException error)
            {
                throw new IOException("La respuesta de tipos de vehículo no es válida.", error);
            }
        }

        public async Task<TipoVehiculoAdministracionDTO> GuardarAsync(
            int? idTipoVehiculo,
            GuardarTipoVehiculoAdministracionDTO tipo,
            CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            if (tipo == null) throw new ArgumentNullException(nameof(tipo));

            var method = idTipoVehiculo.HasValue ? HttpMethod.Put : HttpMethod.Post;
            var path = idTipoVehiculo.HasValue
                ? RutaAdministracion + "/" + idTipoVehiculo.Value
                : RutaAdministracion;
            var body = await EnviarAsync(method, path, tipo, cancellationToken);
            try
            {
                return JsonConvert.DeserializeObject<TipoVehiculoAdministracionDTO>(body)
                    ?? throw new IOException("El API no devolvió el tipo de vehículo guardado.");
            }
            catch (JsonException error)
            {
                throw new IOException("La respuesta del tipo de vehículo guardado no es válida.", error);
            }
        }

        public async Task DesactivarAsync(int idTipoVehiculo, CancellationToken cancellationToken)
        {
            VerificarAdministrador();
            await EnviarAsync(HttpMethod.Delete, RutaAdministracion + "/" + idTipoVehiculo,
                null, cancellationToken);
        }

        private static void VerificarAdministrador()
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar tipos de vehículo.");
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
                        throw new IOException("La respuesta de tipos de vehículo es demasiado grande.");
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, baseUrl, false);
                        throw new UnauthorizedAccessException("La sesión venció. Inicie sesión nuevamente.");
                    }
                    if (response.StatusCode == HttpStatusCode.Forbidden)
                        throw new UnauthorizedAccessException("Solo administradores pueden administrar tipos de vehículo.");
                    if (!response.IsSuccessStatusCode)
                    {
                        var detail = LeerError(body) ?? (method == HttpMethod.Get
                            ? "No se pudieron cargar los tipos de vehículo."
                            : "No se pudo guardar el tipo de vehículo. Revise sus datos e intente nuevamente.");
                        throw new IOException($"HTTP {(int)response.StatusCode} ({response.StatusCode}): {detail}");
                    }
                    return body;
                }
            }
        }

        private static string? LeerError(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return null;
            try
            {
                var json = JToken.Parse(body);
                if (json.Type == JTokenType.String) return json.Value<string>();
                var objeto = json as JObject;
                return objeto?["detail"]?.Value<string>()
                    ?? objeto?["title"]?.Value<string>()
                    ?? objeto?["message"]?.Value<string>();
            }
            catch (JsonReaderException)
            {
                return null;
            }
        }
    }
}
