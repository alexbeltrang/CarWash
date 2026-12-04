using CarWash.DTOs;
using CarWash.Utilidades;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace CarWash.Controladores
{
    public sealed class OperarioAdministracionController
    {
        private static readonly HttpClient HttpClient = new HttpClient(
            new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        private static readonly string ApiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];

        static OperarioAdministracionController()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
        }

        public async Task<OperarioAdministracionCatalogoDTO> ObtenerAsync(CancellationToken cancellationToken)
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar operarios.");

            var body = await EnviarAsync(
                HttpMethod.Get,
                "api/Operarios/Administracion",
                null,
                cancellationToken);
            return ConstruirCatalogoDesdeRespuesta(body);
        }

        public async Task<OperarioAdministracionDTO> GuardarAsync(
            int? idOperario,
            GuardarOperarioAdministracionDTO operario,
            CancellationToken cancellationToken)
        {
            if (!clsConnection.EsAdministrador)
                throw new UnauthorizedAccessException("Solo administradores pueden administrar operarios.");

            var method = idOperario.HasValue ? HttpMethod.Put : HttpMethod.Post;
            var path = idOperario.HasValue
                ? "api/Operarios/Administracion/" + idOperario.Value
                : "api/Operarios/Administracion";
            string body;
            try
            {
                body = await EnviarAsync(method, path, operario, cancellationToken);
            }
            catch (IOException error) when (EsRutaAdministracionInvalida(error))
            {
                var legacyPath = idOperario.HasValue
                    ? "api/Operarios/" + idOperario.Value
                    : "api/Operarios";
                body = await EnviarAsync(method, legacyPath, operario, cancellationToken);
            }

            try
            {
                return JsonConvert.DeserializeObject<OperarioAdministracionDTO>(body)
                    ?? throw new IOException("La respuesta del operario guardado no es válida.");
            }
            catch (JsonException)
            {
                throw new IOException("La respuesta del operario guardado no es válida.");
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
                    request.Content = new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");

                using (var response = await HttpClient.SendAsync(request, cancellationToken))
                {
                    var body = await response.Content.ReadAsStringAsync();
                    if (body.Length > 2_097_152)
                        throw new IOException("La respuesta de operarios es demasiado grande.");
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, baseUrl, false);
                        throw new UnauthorizedAccessException("La sesión venció. Inicie sesión nuevamente.");
                    }
                    if (response.StatusCode == HttpStatusCode.Forbidden)
                        throw new UnauthorizedAccessException("Solo administradores pueden administrar operarios.");
                    if (!response.IsSuccessStatusCode)
                    {
                        var detail = LeerError(body) ?? (method == HttpMethod.Get
                            ? "No se pudieron cargar los operarios."
                            : "No se pudo guardar el operario. Revise las comisiones y vuelva a intentar.");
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
                var objectValue = json as JObject;
                var detail = objectValue?["detail"]?.Value<string>();
                if (!string.IsNullOrWhiteSpace(detail))
                    return detail;

                var title = objectValue?["title"]?.Value<string>();
                var validation = LeerErroresValidacion(objectValue?["errors"] as JObject);
                if (!string.IsNullOrWhiteSpace(validation))
                    return string.IsNullOrWhiteSpace(title)
                        ? validation
                        : title + Environment.NewLine + validation;

                return title ?? objectValue?["message"]?.Value<string>();
            }
            catch (JsonReaderException)
            {
                return null;
            }
        }

        private static string? LeerErroresValidacion(JObject? errores)
        {
            if (errores == null || !errores.Properties().Any())
                return null;

            var mensajes = new System.Collections.Generic.List<string>();
            foreach (var propiedad in errores.Properties())
            {
                var arreglo = propiedad.Value as JArray;
                if (arreglo == null) continue;
                foreach (var item in arreglo.Values<string>())
                {
                    if (!string.IsNullOrWhiteSpace(item))
                        mensajes.Add(item.Trim());
                }
            }

            return mensajes.Count == 0 ? null : string.Join(Environment.NewLine, mensajes.Distinct());
        }

        private static bool EsRutaAdministracionInvalida(IOException error)
        {
            var mensaje = error.Message ?? string.Empty;
            return mensaje.IndexOf("Administracion", StringComparison.OrdinalIgnoreCase) >= 0
                && mensaje.IndexOf("not valid", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static OperarioAdministracionCatalogoDTO ConstruirCatalogoDesdeRespuesta(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return new OperarioAdministracionCatalogoDTO();

            JToken token;
            try
            {
                token = JToken.Parse(body);
            }
            catch (JsonReaderException)
            {
                throw new IOException("La respuesta de operarios no es válida.");
            }

            if (token is not JObject objeto)
                throw new IOException("El API no devolvió el catálogo administrativo de operarios.");

            var contenedorOperarios = objeto["operarios"] ?? objeto["Operarios"];
            if (contenedorOperarios == null)
                throw new IOException("La respuesta del API no incluye la lista de operarios.");
            return new OperarioAdministracionCatalogoDTO
            {
                Operarios = ConvertirListaOperarios(contenedorOperarios)
            };
        }

        private static System.Collections.Generic.List<OperarioAdministracionDTO> ConvertirListaOperarios(JToken token)
        {
            var listaToken = token as JArray;
            if (listaToken == null)
                return new System.Collections.Generic.List<OperarioAdministracionDTO>();

            var lista = new System.Collections.Generic.List<OperarioAdministracionDTO>();
            foreach (var item in listaToken.OfType<JObject>())
            {
                var id = item.Value<int?>("IdOperario") ?? item.Value<int?>("idOperario") ?? 0;
                var nombres = item.Value<string>("Nombres") ?? item.Value<string>("nombres") ?? string.Empty;
                var apellidos = item.Value<string>("Apellidos") ?? item.Value<string>("apellidos") ?? string.Empty;
                var email = item.Value<string>("Email") ?? item.Value<string>("email");
                var celular = item.Value<string>("Celular") ?? item.Value<string>("celular");
                var isDelete = item.Value<bool?>("IsDelete") ?? item.Value<bool?>("isDelete") ?? false;
                var tokenComisiones = item["Comisiones"] ?? item["comisiones"];
                if (tokenComisiones == null || tokenComisiones.Type == JTokenType.Null)
                    throw new IOException("El API no incluyó las comisiones del operario; verifique la versión del API.");
                var comisiones = ConvertirListaComisiones(tokenComisiones);

                if (id <= 0 && string.IsNullOrWhiteSpace(nombres) && string.IsNullOrWhiteSpace(apellidos))
                    continue;

                lista.Add(new OperarioAdministracionDTO
                {
                    IdOperario = id,
                    Nombres = nombres,
                    Apellidos = apellidos,
                    Email = email,
                    Celular = celular,
                    IsDelete = isDelete,
                    Comisiones = comisiones
                });
            }

            return lista;
        }

        private static System.Collections.Generic.List<OperarioComisionAdministracionDTO> ConvertirListaComisiones(JToken? token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return new System.Collections.Generic.List<OperarioComisionAdministracionDTO>();
            if (token is not JArray filas)
                throw new IOException("La lista de comisiones del operario no es válida.");

            var comisiones = new System.Collections.Generic.List<OperarioComisionAdministracionDTO>();
            foreach (var item in filas)
            {
                if (item is not JObject regla)
                    throw new IOException("Una comisión del operario no es válida.");

                var diaSemana = regla.Value<int?>("DiaSemana") ?? regla.Value<int?>("diaSemana");
                var porcentaje = regla.Value<decimal?>("Porcentaje") ?? regla.Value<decimal?>("porcentaje");
                if (!diaSemana.HasValue || !porcentaje.HasValue)
                    throw new IOException("Una comisión del operario no contiene día o porcentaje.");

                comisiones.Add(new OperarioComisionAdministracionDTO
                {
                    IdOperarioComision = regla.Value<int?>("IdOperarioComision")
                        ?? regla.Value<int?>("idOperarioComision"),
                    DiaSemana = diaSemana.Value,
                    Porcentaje = porcentaje.Value
                });
            }

            return comisiones;
        }
    }
}
