using CarWash.Entidades;
using CarWash.Utilidades;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.Controladores
{
    public class TurnosServiciosController
    {
        private static readonly HttpClient _httpClient;
        private static readonly string _apiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];

        static TurnosServiciosController()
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

        public async Task<long> RegistrarTurnoServicioAsync(TurnoServicios turno)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Post,
                $"{_apiBaseUrl}/api/TurnoServicios/RegistrarTurnoServicio"))
            {
                clsConnection.AddSessionCredential(request);
                request.Content = new StringContent(JsonConvert.SerializeObject(turno), Encoding.UTF8, "application/json");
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
                    var apiResponse = JsonConvert.DeserializeObject<TurnoServicios>(json);
                    if (apiResponse == null || apiResponse.idTunoServicios <= 0)
                        throw new System.IO.IOException("El servidor no confirmo el servicio del ingreso.");
                    return apiResponse.idTunoServicios;
                }
            }
        }
    }
}
