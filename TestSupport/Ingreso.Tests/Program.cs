using CarWash.Controladores;
using CarWash.DTOs;
using CarWash.Entidades;
using CarWash.Presentacion.Operacion;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var portProbe = new TcpListener(IPAddress.Loopback, 0);
        portProbe.Start();
        int port = ((IPEndPoint)portProbe.LocalEndpoint).Port;
        portProbe.Stop();
        string origin = $"http://127.0.0.1:{port}";
        var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
        config.AppSettings.Settings.Remove("ApiBaseUrl");
        config.AppSettings.Settings.Add("ApiBaseUrl", origin);
        config.Save(ConfigurationSaveMode.Modified);
        ConfigurationManager.RefreshSection("appSettings");

        using (var listener = new HttpListener())
        {
            listener.Prefixes.Add(origin + "/");
            listener.Start();
            SetSession(origin);
            using (var form = new FrmIngresoVehiculo())
            {
                var validateCaja = typeof(FrmIngresoVehiculo).GetMethod("validaCajadiariaAsync",
                    BindingFlags.Instance | BindingFlags.NonPublic)!;
                var cajaResponse = Reply(listener, 200, "{\"idCaja\":37,\"Estado\":true}");
                var validation = (Task<bool>)validateCaja.Invoke(form, null)!;
                Pump(validation);
                Verify(validation.Result, "active cash box accepted");
                var caja = (CajaDiaria)typeof(FrmIngresoVehiculo).GetField("cajaDiaria",
                    BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(form)!;
                Verify(caja.idCaja == 37, "queried cash box assigned to form, not a shadow variable");
                Verify(PumpResult(cajaResponse).Authorization.StartsWith("Bearer "), "cash query uses session");

                var controller = new TurnosController();
                var response = Reply(listener, 200, "{\"IdTurno\":501}");
                Verify(PumpResult(controller.RegistrarTurnoAsync(new Turnos
                {
                    Placa = "TEST123", idCajaDiaria = caja.idCaja
                })) == 501, "confirmed registration ID returned");
                var saved = PumpResult(response);
                Verify(saved.Path == "/api/Turnos/RegistrarTurno" &&
                    JObject.Parse(saved.Body).Value<int>("idCajaDiaria") == 37,
                    "registration sends real cash box ID");
                Verify(saved.Authorization.StartsWith("Bearer "), "registration uses session");
                VerifyCreateContract(JObject.Parse(saved.Body));

                response = Reply(listener, 400, "{\"message\":\"Invalid cash box\"}");
                Expect<CajaHttpException>(() => PumpResult(controller.RegistrarTurnoAsync(new Turnos())));
                Pump(response);

                response = Reply(listener, 409, "{\"code\":\"CLIENT_UPDATE_REQUIRED\"}");
                var conflict = Expect<CajaHttpException>(() => PumpResult(controller.RegistrarTurnoAsync(new Turnos())));
                Verify(conflict.Status == 409 && conflict.Code == "CLIENT_UPDATE_REQUIRED" &&
                    conflict.Message.Contains("actualizado"), "conflict reason is preserved and translated");
                Pump(response);

                response = Reply(listener, 200, "{}");
                Expect<IOException>(() => PumpResult(controller.RegistrarTurnoAsync(new Turnos())));
                Pump(response);

                var services = new TurnosServiciosController();
                response = Reply(listener, 200, "{\"idTunoServicios\":601}");
                Verify(PumpResult(services.RegistrarTurnoServicioAsync(new TurnoServicios
                {
                    IdTurno = 501, idServicios = 7
                })) == 601, "confirmed service ID returned");
                Verify(PumpResult(response).Authorization.StartsWith("Bearer "), "service save uses session");

                response = Reply(listener, 503, "{}");
                Expect<CajaHttpException>(() => PumpResult(services.RegistrarTurnoServicioAsync(new TurnoServicios())));
                Pump(response);

                response = Reply(listener, 200, "{\"idTunoServicios\":0}");
                Expect<IOException>(() => PumpResult(services.RegistrarTurnoServicioAsync(new TurnoServicios())));
                Pump(response);

                response = Reply(listener, 503, "{\"code\":\"CAJA_UNAVAILABLE\"}");
                Expect<CajaHttpException>(() => Pump((Task<bool>)validateCaja.Invoke(form, null)!));
                Pump(response);

                response = Reply(listener, 401, "{}");
                Expect<UnauthorizedAccessException>(() => PumpResult(controller.RegistrarTurnoAsync(new Turnos())));
                Pump(response);
                Expect<UnauthorizedAccessException>(() => PumpResult(controller.RegistrarTurnoAsync(new Turnos())));
            }
            SetSession(origin);
            VerifySaveClick(listener);
            VerifyUpdateClick(listener, true);
            VerifyUpdateClick(listener, false);
            VerifyUpdateRecovery(listener);
            VerifyUpdateLoad(listener, false);
            VerifyUpdateLoad(listener, true);
            listener.Stop();
        }
        Console.WriteLine("Ingreso regression checks passed (loopback API only).");
        return 0;
    }

    private static void SetSession(string origin)
    {
        var session = typeof(TurnosController).Assembly.GetType("CarWash.Utilidades.clsConnection")!;
        session.GetMethod("SetApiSession")!.Invoke(null, new object[]
        {
            Convert.ToBase64String(new byte[32]).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
            origin, false
        });
    }

    private static void VerifySaveClick(HttpListener listener)
    {
        using (var form = new FrmIngresoVehiculo { CloseAfterCompletion = true })
        {
            form.BindingContext = new BindingContext();
            var combo = (ComboBox)form.Controls["cmbTipoVehiculo"];
            combo.DisplayMember = "Nombre";
            combo.ValueMember = "IdTipoVehiculo";
            combo.DataSource = new List<TipoVehiculo>
            {
                new TipoVehiculo { IdTipoVehiculo = 0, Nombre = "-- Seleccione --" },
                new TipoVehiculo { IdTipoVehiculo = 1, Nombre = "Test vehicle" }
            };
            combo.SelectedValue = 1;
            typeof(FrmIngresoVehiculo).GetField("servicios", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(form, new List<ServicioComboDTO>
                {
                    new ServicioComboDTO { idServicio = 7, idTipoVehiculo = 1, precio = 100, precioBaseComision = 50 }
                });
            var list = (CheckedListBox)form.Controls["lstServiciosVehiculo"];
            list.Items.Add(new ServicioListaDTO { idServicio = 7, Nombre = "Test service" });
            list.SetItemChecked(0, true);
            form.Controls["txtPlaca"].Text = "TEST123";
            form.Controls["txtCorreoElectronico"].Text = "test@example.invalid";
            form.Controls["txtValor"].Text = "100";
            form.Controls["txtValorBase"].Text = "50";
            var validate = typeof(FrmIngresoVehiculo).GetMethod("ValidarCampos",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            combo.SelectedValue = 0;
            Verify(!(bool)validate.Invoke(form, null)!, "placeholder vehicle type rejected");
            combo.SelectedValue = 1;
            Verify((bool)validate.Invoke(form, null)!, "completed entry accepted");

            var server = Task.Run(async () =>
            {
                int registrations = 0;
                for (int i = 0; i < 7; i++)
                {
                    var context = await listener.GetContextAsync();
                    var path = context.Request.Url!.AbsolutePath;
                    string body;
                    using (var reader = new StreamReader(context.Request.InputStream))
                        body = await reader.ReadToEndAsync();
                    string response;
                    switch (path)
                    {
                        case "/api/CajaDiaria/getCajaActiva": response = "{\"idCaja\":37,\"Estado\":true}"; break;
                        case "/api/TurnosDiarios/ByFecha": response = "[]"; break;
                        case "/api/TurnosDiarios/RegistrarTurnoDiario": response = "{\"Id\":1}"; break;
                        case "/api/Turnos/RegistrarTurno":
                            VerifyCreateContract(JObject.Parse(body));
                            Verify(JObject.Parse(body).Value<int>("idCajaDiaria") == 37, "save click sends active cash box");
                            registrations++;
                            response = "{\"IdTurno\":701}";
                            break;
                        case "/api/TurnoServicios/RegistrarTurnoServicio":
                            Verify(JObject.Parse(body).Value<int>("IdTurno") == 701 &&
                                JObject.Parse(body).Value<int>("idServicios") == 7, "save click links selected service");
                            response = "{\"idTunoServicios\":801}";
                            break;
                        case "/api/Turnos/701/notificacion-email": response = "{}"; break;
                        case "/api/RetiroVehiculos/701/impresiones/ingreso":
                            response = "{\"SolicitudId\":\"11111111-1111-1111-1111-111111111111\",\"IdTurno\":701,\"AnchoMm\":60,\"Impresora\":\"Mock only\",\"Estado\":\"SUBMITTED\"}";
                            break;
                        default: throw new InvalidOperationException("Unexpected local route: " + path);
                    }
                    byte[] bytes = Encoding.UTF8.GetBytes(response);
                    context.Response.ContentType = "application/json";
                    context.Response.ContentLength64 = bytes.Length;
                    await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    context.Response.Close();
                }
                Verify(registrations == 1, "repeated save click does not duplicate entry");
            });
            var save = typeof(FrmIngresoVehiculo).GetMethod("btnGuardar_Click",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            save.Invoke(form, new object[] { form.Controls["btnGuardar"], EventArgs.Empty });
            save.Invoke(form, new object[] { form.Controls["btnGuardar"], EventArgs.Empty });
            Pump(server);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (form.DialogResult != DialogResult.OK)
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Save click did not complete.");
                Application.DoEvents();
                Thread.Sleep(10);
            }
            Verify(form.DialogResult == DialogResult.OK, "save workflow completes successfully");
        }
    }

    private static void VerifyCreateContract(JObject body)
    {
        Verify(body["FechaHoraFin"] == null && body["idClienteCredito"] == null,
            "new entry omits nullable exit/credit values that trigger CLIENT_UPDATE_REQUIRED");
        Verify(body["IdTurno"] == null && body["Pagado"] == null && body["Estado"] == null &&
            body["PagadoNomina"] == null && body["ValorComision"] == null && body["PorcentajeComision"] == null,
            "new entry does not send protected lifecycle or financial state");
        Verify(body["FechaHoraAsignacionOperario"] == null && body["idOperario"] == null,
            "new entry does not assign an operator implicitly");
    }

    private static void VerifyUpdateClick(HttpListener listener, bool success)
    {
        using (var form = new FrmActualizarEntrada(419))
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FrmActualizarEntrada);
            Control Field(string name) => (Control)type.GetField(name, flags)!.GetValue(form)!;
            type.GetField("cargando", flags)!.SetValue(form, true);
            type.GetField("turno", flags)!.SetValue(form, new Turnos
            {
                IdTurno = 419, Placa = "TEST123", idCajaDiaria = 50
            });
            type.GetField("resumen", flags)!.SetValue(form, new CajaResumenDTO
            {
                IdCaja = 50, Revision = 7, Estado = "ABIERTA"
            });
            form.BindingContext = new BindingContext();
            var combo = (ComboBox)Field("cmbTipoVehiculo");
            combo.DisplayMember = "Nombre";
            combo.ValueMember = "IdTipoVehiculo";
            combo.DataSource = new List<TipoVehiculo> { new TipoVehiculo { IdTipoVehiculo = 1, Nombre = "Test type" } };
            combo.SelectedValue = 1;
            var list = (CheckedListBox)Field("clbServicios");
            list.Items.Add(new ServicioListaDTO { idServicio = 7, Nombre = "Test service" }, true);
            Field("txtPlaca").Text = "TEST123";
            Field("txtCliente").Text = "Test client";
            Field("txtCorreo").Text = "fixture@example.invalid";
            Field("txtValor").Text = "230000";
            Field("txtValorBase").Text = "180000";
            type.GetField("cargando", flags)!.SetValue(form, false);
            var response = Task.Run(async () =>
            {
                var context = await listener.GetContextAsync();
                string body;
                using (var reader = new StreamReader(context.Request.InputStream)) body = await reader.ReadToEndAsync();
                var command = JObject.Parse(body);
                Verify(context.Request.HttpMethod == "POST" && context.Request.Url!.AbsolutePath == "/api/Turnos/419/entrada",
                    "update uses selected turn and audited route, not legacy writer or plate");
                Verify(command.Value<int>("IdCaja") == 50 && command.Value<long>("RevisionEsperada") == 7 &&
                    command.Value<string>("Valor") == "230000" && command.Value<string>("ValorBaseComision") == "180000",
                    "update sends loaded revision and invariant monetary strings");
                Verify(command["IdServicios"]!.ToObject<int[]>()![0] == 7, "update sends checked services");
                string result = success ? JObject.FromObject(new
                {
                    IdOperacion = command["IdOperacion"]!.ToObject<Guid>(), HttpStatus = 200,
                    Resultado = new { idTurno = 419, idCaja = 50 },
                    Revisiones = new Dictionary<int, long> { [50] = 8 }, ConfirmadaEnUtc = DateTimeOffset.UtcNow
                }).ToString() : "{\"code\":\"STALE_SUMMARY\"}";
                context.Response.StatusCode = success ? 200 : 409;
                byte[] bytes = Encoding.UTF8.GetBytes(result);
                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                context.Response.Close();
            });
            var save = type.GetMethod("btnGuardar_Click", flags)!;
            save.Invoke(form, new object[] { form, EventArgs.Empty });
            save.Invoke(form, new object[] { form, EventArgs.Empty });
            Pump(response);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            var label = Field("lblEstado");
            while (success ? form.DialogResult != DialogResult.OK : !label.Text.Contains("STALE_SUMMARY"))
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Update handler did not finish.");
                Application.DoEvents();
                Thread.Sleep(10);
            }
            if (!success)
            {
                Verify(Field("txtValor").Text == "230000", "rejection preserves edits");
                Verify(!Field("btnGuardar").Enabled, "stale revision requires reopening, not silent overwrite");
            }
        }
    }

    private static void VerifyUpdateRecovery(HttpListener listener)
    {
        var client = new CajaComandosClient();
        var command = new CajaEntradaDTO { IdCaja = 50, RevisionEsperada = 7, IdTipoVehiculo = 1,
            Valor = "230", ValorBaseComision = "180", IdServicios = new[] { 7 } };
        var response = Reply(listener, 503, "{\"code\":\"CAJA_UNAVAILABLE\"}");
        Expect<CajaHttpException>(() => Pump(client.ActualizarEntradaAsync(419, command, CancellationToken.None)));
        Pump(response);
        response = Reply(listener, 200, JObject.FromObject(new
        {
            command.IdOperacion, HttpStatus = 200, Resultado = new { idTurno = 419, idCaja = 50 },
            Revisiones = new Dictionary<int, long> { [50] = 8 }, ConfirmadaEnUtc = DateTimeOffset.UtcNow
        }).ToString());
        Verify(PumpResult(client.ActualizarEntradaAsync(419, command, CancellationToken.None)).IdOperacion == command.IdOperacion,
            "uncertain update recovers same operation");
        Verify(PumpResult(response).Path == "/api/CajaDiaria/operaciones/" + command.IdOperacion,
            "retry consults operation result instead of sending another update");
    }

    private static void VerifyUpdateLoad(HttpListener listener, bool changeRevision)
    {
        using (var form = new FrmActualizarEntrada(419))
        {
            var server = Task.Run(async () =>
            {
                int summaries = 0;
                for (int i = 0; i < 7; i++)
                {
                    var context = await listener.GetContextAsync();
                    string result;
                    switch (context.Request.Url!.AbsolutePath)
                    {
                        case "/api/Turnos/GetById":
                            result = "{\"IdTurno\":419,\"idCajaDiaria\":50,\"Placa\":\"TEST123\",\"IdTipoVehiculo\":1,\"Valor\":230000,\"ValorBaseComision\":180000,\"CorreoElectronico\":\"fixture@example.invalid\"}";
                            break;
                        case "/api/CajaDiaria/50/resumen":
                            summaries++;
                            result = JObject.FromObject(new
                            {
                                IdCaja = 50, Estado = "ABIERTA", Revision = changeRevision && summaries == 2 ? 8 : 7,
                                ResumenToken = new string('0', 64)
                            }).ToString();
                            break;
                        case "/api/TipoVehiculo/GetAll":
                            result = "[{\"IdTipoVehiculo\":1,\"Nombre\":\"Test type\"}]";
                            break;
                        case "/api/Servicios/GetListaCompletaServicios":
                            result = "[{\"idServicio\":7,\"idTipoVehiculo\":1,\"Nombre\":\"Test service\",\"precio\":230000,\"precioBaseComision\":180000}]";
                            break;
                        case "/api/Servicios/ServiciosPorTurno":
                            result = "[{\"idServicio\":7,\"Nombre\":\"Test service\"}]";
                            break;
                        default: throw new InvalidOperationException("Unexpected update-load route: " + context.Request.Url.AbsolutePath);
                    }
                    byte[] bytes = Encoding.UTF8.GetBytes(result);
                    context.Response.ContentType = "application/json";
                    context.Response.ContentLength64 = bytes.Length;
                    await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    context.Response.Close();
                }
            });
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var load = (Task)typeof(FrmActualizarEntrada).GetMethod("CargarEntradaAsync", flags)!.Invoke(form, null)!;
            Pump(load);
            Pump(server);
            var save = (Button)typeof(FrmActualizarEntrada).GetField("btnGuardar", flags)!.GetValue(form)!;
            Verify(save.Enabled != changeRevision, "loading enables save only for a coherent cash revision and entry snapshot");
            if (changeRevision)
            {
                var label = (Label)typeof(FrmActualizarEntrada).GetField("lblEstado", flags)!.GetValue(form)!;
                Verify(label.Text.Contains("cambio"), "load-time concurrent changes are visible instead of overwritten");
            }
        }
    }

    private static Task<Request> Reply(HttpListener listener, int status, string body) => Task.Run(async () =>
    {
        var context = await listener.GetContextAsync();
        string requestBody;
        using (var reader = new StreamReader(context.Request.InputStream))
            requestBody = await reader.ReadToEndAsync();
        var request = new Request
        {
            Path = context.Request.Url!.AbsolutePath,
            Body = requestBody,
            Authorization = context.Request.Headers["Authorization"] ?? ""
        };
        byte[] bytes = Encoding.UTF8.GetBytes(body);
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
        context.Response.Close();
        return request;
    });

    private static void Pump(Task task)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!task.IsCompleted)
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Local regression check timed out.");
            Application.DoEvents();
            Thread.Sleep(10);
        }
        task.GetAwaiter().GetResult();
    }

    private static T PumpResult<T>(Task<T> task)
    {
        Pump(task);
        return task.GetAwaiter().GetResult();
    }

    private static T Expect<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new InvalidOperationException("Expected visible failure: " + typeof(T).Name);
    }

    private static void Verify(bool value, string description)
    {
        if (!value) throw new InvalidOperationException(description);
    }

    private sealed class Request
    {
        public string Path = "";
        public string Body = "";
        public string Authorization = "";
    }
}
