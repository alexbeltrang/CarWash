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
    public sealed class PlantillasWhatsAppManualController
    {
        private static readonly HttpClient Client =
            new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                Timeout = TimeSpan.FromSeconds(20)
            };

        private readonly string baseUrl =
            (ConfigurationManager.AppSettings["ApiBaseUrl"] ?? string.Empty).TrimEnd('/');

        public async Task<List<PlantillaWhatsAppManualDTO>> ConsultarAdministracionAsync(
            CancellationToken cancellationToken)
        {
            var result = await SendAsync<List<PlantillaWhatsAppManualDTO>>(
                HttpMethod.Get, "administracion", null, cancellationToken);
            if (result == null || result.Count == 0)
                throw new IOException("El servidor no devolvio plantillas de WhatsApp.");
            return result;
        }

        public async Task<List<PlantillaWhatsAppManualDTO>> ConsultarActivasAsync(
            CancellationToken cancellationToken)
        {
            var result = await SendAsync<List<PlantillaWhatsAppManualDTO>>(
                HttpMethod.Get, string.Empty, null, cancellationToken);
            return result ?? throw new IOException("El servidor no devolvio las plantillas activas.");
        }

        public async Task<PlantillaWhatsAppManualDTO> GuardarAsync(
            string tipo,
            string contenido,
            bool activa,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(tipo))
                throw new ArgumentException("Seleccione un tipo de plantilla.", nameof(tipo));
            var result = await SendAsync<PlantillaWhatsAppManualDTO>(
                HttpMethod.Put,
                Uri.EscapeDataString(tipo.Trim()),
                new GuardarPlantillaWhatsAppManualDTO { Contenido = contenido, Activa = activa },
                cancellationToken);
            if (result == null || !string.Equals(result.Tipo, tipo.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new IOException("La respuesta de la plantilla no es valida.");
            return result;
        }

        private async Task<T?> SendAsync<T>(
            HttpMethod method,
            string path,
            object? body,
            CancellationToken cancellationToken)
        {
            using (var request = new HttpRequestMessage(
                method, baseUrl + "/api/PlantillasWhatsAppManual/" + path))
            {
                clsConnection.AddSessionCredential(request);
                if (body != null)
                    request.Content = new StringContent(
                        JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");

                using (var response = await Client.SendAsync(request, cancellationToken))
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, baseUrl, false);
                        throw new UnauthorizedAccessException("La sesion vencio. Inicie sesion nuevamente.");
                    }
                    if (!response.IsSuccessStatusCode)
                    {
                        if (response.StatusCode == HttpStatusCode.Forbidden)
                            throw new UnauthorizedAccessException("Solo administradores pueden administrar las plantillas.");
                        var detail = ReadProblemTitle(responseBody);
                        throw new IOException(string.IsNullOrWhiteSpace(detail)
                            ? "No se pudo completar la operacion de plantillas de WhatsApp."
                            : detail);
                    }
                    if (responseBody.Length > 1_000_000)
                        throw new IOException("La respuesta de plantillas de WhatsApp es demasiado grande.");
                    var result = JsonConvert.DeserializeObject<T>(responseBody);
                    if (result == null)
                        throw new IOException("El servidor devolvio una respuesta de plantilla no valida.");
                    return result;
                }
            }
        }

        private static string? ReadProblemTitle(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return null;
            try { return JObject.Parse(body).Value<string>("title"); }
            catch (JsonReaderException) { return null; }
        }
    }
}
