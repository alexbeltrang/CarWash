using CarWash.DTOs;
using CarWash.Entidades;
using CarWash.Utilidades;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.Controladores
{
    public class TurnosController
    {
        private static readonly HttpClient _httpClient;
        private static readonly string _apiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];

        static TurnosController()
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

        public Turnos consultaTurnoId(int IdTurno)
        {
            try
            {
                var urls = new[]
                {
                    $"{_apiBaseUrl}/api/Turnos/GetById?id={IdTurno}",
                    $"{_apiBaseUrl}/api/Turnos/GetById/{IdTurno}"
                };

                foreach (var url in urls)
                {
                    var response = _httpClient
                        .GetAsync(url)
                        .GetAwaiter().GetResult();

                    if (!response.IsSuccessStatusCode)
                        continue;

                    var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    var apiResponse = JsonConvert.DeserializeObject<Turnos>(json, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    if (apiResponse != null && apiResponse.IdTurno > 0)
                        return apiResponse;
                }

                return new Turnos();
            }
            catch (Exception)
            {
                return new Turnos();
            }
        }


        public int ActualizarTurno(Turnos turno)
        {
            try
            {
                var requestBody = JsonConvert.SerializeObject(turno);
                var content = new StringContent(requestBody, Encoding.UTF8, "application/json");

                var response = _httpClient
                    .PutAsync($"{_apiBaseUrl}/api/Turnos/ActualizarTurno/{turno.IdTurno}", content)
                    .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                // Tu endpoint devuelve NoContent (204), así que no hay body
                return turno.IdTurno;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public async Task<int> RegistrarTurnoAsync(Turnos turno)
        {
            var body = new
            {
                turno.NumeroTurno,
                turno.NombreCliente,
                turno.NumeroCelular,
                turno.CorreoElectronico,
                turno.Placa,
                turno.FechaHoraIngreso,
                turno.Marca,
                turno.NumeroOrden,
                turno.Valor,
                turno.ValorBaseComision,
                turno.Observaciones,
                turno.IdTipoVehiculo,
                OperadorOcupado = false,
                turno.idCajaDiaria
            };
            using (var request = new HttpRequestMessage(HttpMethod.Post,
                $"{_apiBaseUrl}/api/Turnos/RegistrarTurno"))
            {
                clsConnection.AddSessionCredential(request);
                request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
                using (var response = await _httpClient.SendAsync(request))
                {
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        clsConnection.SetApiSession(null, _apiBaseUrl, false);
                        throw new UnauthorizedAccessException("La sesion vencio. Inicie sesion nuevamente.");
                    }
                    var json = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                        throw new CajaHttpException((int)response.StatusCode,
                            CajaComandosClient.ReadErrorCode(response.StatusCode, json));
                    var apiResponse = JsonConvert.DeserializeObject<Turnos>(json,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                    if (apiResponse == null || apiResponse.IdTurno <= 0)
                        throw new System.IO.IOException("El servidor no confirmo el identificador del ingreso.");
                    return apiResponse.IdTurno;
                }
            }
        }

        public bool NotificarEmail(int idTurno)
        {
            try
            {
                var response = _httpClient
                    .PostAsync($"{_apiBaseUrl}/api/Turnos/{idTurno}/notificacion-email", null)
                    .GetAwaiter().GetResult();
                return response.IsSuccessStatusCode;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public Turnos BuscarByPlaca(string placa)
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Turnos/BuscarPorPlaca?placa={placa}")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<Turnos>(json, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                return apiResponse;
            }
            catch (Exception)
            {
                return new Turnos();
            }
        }
        public List<ServicioNominaDTO> PendientesNomina(
            int idOperario,
            DateTime fechaInicial,
            DateTime fechaFinal)
        {
            try
            {
                string url = $"{_apiBaseUrl}/api/Turnos/PendientesNomina" +
                             $"?idOperario={idOperario}" +
                             $"&fechaInicial={fechaInicial:yyyy-MM-dd}" +
                             $"&fechaFinal={fechaFinal:yyyy-MM-dd}";

                var response = _httpClient
                    .GetAsync(url)
                    .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content
                    .ReadAsStringAsync()
                    .GetAwaiter()
                    .GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<ServicioNominaDTO>>(json);

                return apiResponse ?? throw new JsonException(
                    "La respuesta de turnos pendientes de nómina no contiene una lista.");
            }
            catch (HttpRequestException error)
            {
                throw new InvalidOperationException("No se pudieron consultar los turnos pendientes de nómina.", error);
            }
            catch (JsonException error)
            {
                throw new InvalidOperationException("La respuesta de turnos pendientes de nómina no es válida.", error);
            }
        }
        public List<IngresoVehiculoDTO> HistoricoByPlaca(string placa)
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Turnos/HistorialPorPlaca?placa={placa}")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<IngresoVehiculoDTO>>(json);

                return apiResponse;
            }
            catch (Exception)
            {
                return new List<IngresoVehiculoDTO>();
            }
        }
        public List<GestionVehiculosDTO> VehiculoEnProceso(int idTurno)
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Turnos/VehiculoEnProceso?idTurno={idTurno}")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<GestionVehiculosDTO>(json);

                return apiResponse != null
                    ? new List<GestionVehiculosDTO> { apiResponse }
                    : new List<GestionVehiculosDTO>();
            }
            catch (Exception)
            {
                return new List<GestionVehiculosDTO>();
            }
        }
        public List<GestionVehiculosDTO> VehiculosEnProceso()
        {
            var response = _httpClient
               .GetAsync($"{_apiBaseUrl}/api/Turnos/VehiculosEnProceso")
               .GetAwaiter().GetResult();

            response.EnsureSuccessStatusCode();

            var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            var apiResponse = JsonConvert.DeserializeObject<List<GestionVehiculosDTO>>(json);

            return apiResponse ?? new List<GestionVehiculosDTO>();
        }

        public List<DashboardOperadoresDTO> DashboardOperadores()
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Turnos/DashboardOperadores")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<DashboardOperadoresDTO>>(json);

                return apiResponse ?? new List<DashboardOperadoresDTO>();
            }
            catch (Exception)
            {
                return new List<DashboardOperadoresDTO>();
            }
        }


        public List<Turnos> GetallActivos()
        {
            try
            {
                var response = _httpClient
                   .GetAsync($"{_apiBaseUrl}/api/Turnos/GetallActivos")
                   .GetAwaiter().GetResult();

                response.EnsureSuccessStatusCode();

                var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                var apiResponse = JsonConvert.DeserializeObject<List<Turnos>>(json, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                return apiResponse ?? new List<Turnos>();
            }
            catch (Exception)
            {
                return new List<Turnos>();
            }
        }
    }
}
