using System.Net;
using System.Net.Http.Json;
using AutoShop.Api;
using AutoShop.Api.TiempoReal;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace AutoShop.Tests.Avanzado;

// Avanzado 15 · La API y el hub, en memoria: WebApplicationFactory arranca la aplicación REAL (mismo ApiTaller.Crear)
// sobre un TestServer, sin puertos ni red. El cliente .NET de SignalR se conecta a él con el manejador del TestServer.
// Cada test crea su propia aplicación: la cola es un singleton y los tests no deben compartirla.
public class SignalRTests
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(10);

    // TallerEnVivo solo sirve para decirle a la factoría en qué ensamblado está la aplicación.
    private sealed class FabricaApi : WebApplicationFactory<TallerEnVivo>;

    private static async Task<HubConnection> ConectarAsync(FabricaApi fabrica)
    {
        HubConnection conexion = new HubConnectionBuilder()
            .WithUrl(new Uri(fabrica.Server.BaseAddress, TallerHub.Ruta.TrimStart('/')), opciones =>
            {
                opciones.HttpMessageHandlerFactory = _ => fabrica.Server.CreateHandler();
                opciones.Transports = HttpTransportType.LongPolling;   // TestServer no abre WebSockets por este camino
            })
            .Build();
        await conexion.StartAsync();
        return conexion;
    }

    [Fact]
    public async Task LlegaUnVehiculo_TodosLosConectadosRecibenElTurno()
    {
        await using FabricaApi fabrica = new();
        await using HubConnection pantalla = await ConectarAsync(fabrica);
        TaskCompletionSource<TurnoDto> recibido = new(TaskCreationOptions.RunContinuationsAsynchronously);
        pantalla.On<TurnoDto>(nameof(IClienteTaller.VehiculoEnCola), turno => recibido.TrySetResult(turno));

        HttpResponseMessage respuesta = await fabrica.CreateClient().PostAsync("/cola/1234-bcd", null);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(new TurnoDto(1, "Seat León", 1), await recibido.Task.WaitAsync(Espera));
    }

    [Fact]
    public async Task Inspeccion_SoloLaRecibeQuienSigueEsaMatricula()
    {
        await using FabricaApi fabrica = new();
        await using HubConnection ana = await ConectarAsync(fabrica);
        await using HubConnection luis = await ConectarAsync(fabrica);
        List<InspeccionDto> paraAna = [];
        List<InspeccionDto> paraLuis = [];
        TaskCompletionSource anaRecibe = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource luisRecibe = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ana.On<InspeccionDto>(nameof(IClienteTaller.InspeccionTerminada), i => { paraAna.Add(i); anaRecibe.TrySetResult(); });
        luis.On<InspeccionDto>(nameof(IClienteTaller.InspeccionTerminada), i => { paraLuis.Add(i); luisRecibe.TrySetResult(); });
        await ana.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "1234 BCD");
        await luis.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "5678 DFG");
        HttpClient http = fabrica.CreateClient();

        await http.PostAsJsonAsync("/inspecciones/1234 BCD", new PeticionInspeccion("ana@example.com", ["Frenos"]));
        await http.PostAsJsonAsync("/inspecciones/5678 DFG", new PeticionInspeccion("luis@example.com", []));
        await Task.WhenAll(anaRecibe.Task, luisRecibe.Task).WaitAsync(Espera);

        // Los mensajes de una conexión llegan en orden: si Luis hubiera recibido la de Ana, sería la primera.
        InspeccionDto deAna = Assert.Single(paraAna);
        Assert.Equal(("1234 BCD", false, "Frenos"), (deAna.Matricula, deAna.Aprobado, deAna.Defectos.Single()));
        Assert.Equal("5678 DFG", Assert.Single(paraLuis).Matricula);
    }

    [Fact]
    public async Task SeguirVehiculo_DevuelveLaMatriculaNormalizadaYRechazaLasInvalidas()
    {
        await using FabricaApi fabrica = new();
        await using HubConnection conexion = await ConectarAsync(fabrica);

        Assert.Equal("1234 BCD", await conexion.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "1234-bcd"));

        HubException error = await Assert.ThrowsAsync<HubException>(() => conexion.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "no vale"));
        Assert.Contains("no es una matrícula válida", error.Message, StringComparison.Ordinal);   // el texto de la HubException llega al cliente
    }

    [Fact]
    public async Task Http_CodigosDeRespuesta()
    {
        await using FabricaApi fabrica = new();
        HttpClient http = fabrica.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/cola/0000 BBB", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync("/cola/atender", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/cola/1234 BCD", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync("/cola/1234 BCD", null)).StatusCode);   // ya está en la cola
        Assert.Equal(["Seat León"], await http.GetFromJsonAsync<string[]>("/cola") ?? []);
        Assert.Equal(HttpStatusCode.NotFound,
            (await http.PostAsJsonAsync("/inspecciones/0000 BBB", new PeticionInspeccion("a@example.com", []))).StatusCode);
    }

    // Diez llegadas a la vez desde diez peticiones: la cola (que no es segura entre hilos) no se corrompe porque
    // TallerEnVivo serializa el acceso. Solo caben 5: las demás reciben 409.
    [Fact]
    public async Task PeticionesSimultaneas_NoCorrompenLaCola()
    {
        await using FabricaApi fabrica = new();
        HttpClient http = fabrica.CreateClient();
        string[] matriculas = ["1234 BCD", "5678 DFG", "9012 GHJ", "3456 KLM"];

        HttpResponseMessage[] respuestas = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(i => http.PostAsync($"/cola/{matriculas[i % matriculas.Length]}", null)));

        Assert.Equal(4, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));   // 4 vehículos distintos
        Assert.Equal(4, (await http.GetFromJsonAsync<string[]>("/cola"))!.Length);
    }
}
