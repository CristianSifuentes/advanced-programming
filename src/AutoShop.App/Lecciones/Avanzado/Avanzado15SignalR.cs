using System.Net.Http.Json;
using AutoShop.Api;
using AutoShop.Api.TiempoReal;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 15 · Aplicaciones en tiempo real con SignalR
// https://www.netmentor.es/entrada/aplicaciones-tiempo-real-signalr
//
// En el proyecto:
//   AutoShop.Api                     proyecto web nuevo (minimal APIs + SignalR)
//     TallerHub / IClienteTaller     hub fuertemente tipado; grupos por matrícula
//     PuenteTallerSignalR            los EVENTOS de dominio (lección 2) se reenvían a los clientes con IHubContext
//     TallerEnVivo                   la cola y el repositorio en memoria no son seguros entre hilos: acceso en exclusiva
//     wwwroot/index.html             la pantalla de la sala de espera, con el cliente JavaScript
//   SignalRTests                     la aplicación real en un TestServer y el cliente .NET de SignalR
//
// Esta lección arranca la API DENTRO de este proceso (puerto libre al azar), conecta dos clientes .NET y hace
// peticiones HTTP. Para verla en el navegador: dotnet run --project src/AutoShop.Api y abrir http://localhost:5080
//
// Matices respecto al artículo:
//   - Hub tipado (Hub<IClienteTaller>) en lugar de SendAsync("NombreEnUnString", ...).
//   - Lo que va por la red son DTOs (TurnoDto, InspeccionDto), no los objetos de dominio.
//   - Grupos: no todo es para todos. El resultado de una inspección solo va a quien sigue esa matrícula. (En una
//     aplicación real habría además autenticación: cualquiera podría seguir cualquier matrícula.)
//   - Con más de un servidor, cada uno solo conoce sus conexiones: hace falta un backplane (Redis) o Azure SignalR.
// ============================================================================
public static class Avanzado15SignalR
{
    public static async Task EjecutarAsync()
    {
        await using WebApplication api = ApiTaller.Crear([], builder =>
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");                    // 0 = el sistema elige un puerto libre
            builder.Logging.SetMinimumLevel(LogLevel.Warning);              // sin el registro de cada petición
            builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.None);   // ni el aviso de wwwroot ni la traza del paso 1
        });
        await api.StartAsync();
        Uri direccion = new(api.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.First());
        Console.WriteLine($"\nAPI escuchando en {direccion}");

        await using HubConnection salaDeEspera = await ConectarAsync(direccion, "sala de espera");
        await using HubConnection movilDeAna = await ConectarAsync(direccion, "móvil de Ana");
        TaskCompletionSource inspeccionRecibida = new(TaskCreationOptions.RunContinuationsAsynchronously);
        movilDeAna.On<InspeccionDto>(nameof(IClienteTaller.InspeccionTerminada), _ => inspeccionRecibida.TrySetResult());

        Console.WriteLine("\n--- Paso 1: Ana sigue su coche (grupo de su matrícula) ---");
        Console.WriteLine($"SeguirVehiculo(\"1234-bcd\") → {await movilDeAna.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "1234-bcd")}");
        try
        {
            await movilDeAna.InvokeAsync<string>(nameof(TallerHub.SeguirVehiculo), "no vale");
        }
        catch (Microsoft.AspNetCore.SignalR.HubException ex)
        {
            Console.WriteLine($"SeguirVehiculo(\"no vale\") → HubException: {ex.Message}");
        }

        Console.WriteLine("\n--- Paso 2: llegan vehículos (HTTP) y las pantallas se enteran (SignalR) ---");
        using HttpClient http = new() { BaseAddress = direccion };
        await http.PostAsync("/cola/1234 BCD", null);
        await http.PostAsync("/cola/5678 DFG", null);
        await http.PostAsync("/cola/atender", null);
        await Task.Delay(200);   // solo para que los mensajes se impriman antes del paso siguiente

        Console.WriteLine("\n--- Paso 3: la inspección solo le llega a quien sigue esa matrícula ---");
        await http.PostAsJsonAsync("/inspecciones/1234 BCD", new PeticionInspeccion("ana@example.com", ["Luz de freno fundida"]));
        await http.PostAsJsonAsync("/inspecciones/5678 DFG", new PeticionInspeccion("luis@example.com", []));   // nadie la sigue
        await inspeccionRecibida.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(200);

        await api.StopAsync();
    }

    private static async Task<HubConnection> ConectarAsync(Uri direccion, string nombre)
    {
        HubConnection conexion = new HubConnectionBuilder()
            .WithUrl(new Uri(direccion, TallerHub.Ruta.TrimStart('/')))
            .WithAutomaticReconnect()
            .Build();

        conexion.On<TurnoDto>(nameof(IClienteTaller.VehiculoEnCola), t => Console.WriteLine($"  [{nombre}] Turno {t.Posicion}: {t.Vehiculo} (en espera {t.EnEspera})"));
        conexion.On<TurnoDto>(nameof(IClienteTaller.VehiculoAPasar), t => Console.WriteLine($"  [{nombre}] Pase a boxes: {t.Vehiculo}"));
        conexion.On<InspeccionDto>(nameof(IClienteTaller.InspeccionTerminada), i =>
            Console.WriteLine($"  [{nombre}] {i.Matricula}: {(i.Aprobado ? "favorable" : $"desfavorable ({string.Join(", ", i.Defectos)}), reparar antes del {i.FechaLimite:dd/MM/yyyy}")}"));

        await conexion.StartAsync();
        Console.WriteLine($"Conectado: {nombre}");
        return conexion;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 15)
// ============================================================================

// --- 1 · CS1929: con un hub tipado, Clients.All es un IClienteTaller: SendAsync (extensión de IClientProxy) no aplica ---
// IHubContext<TallerHub, IClienteTaller> hub = null!; await hub.Clients.All.SendAsync("VehiculoEnCola", turno);

// --- 2 · En ejecución: un método de la interfaz del cliente que no devuelve Task ---
// interface IClienteMal { void VehiculoEnCola(TurnoDto t); }  → InvalidOperationException al crear el proxy del hub tipado.

// --- 3 · En ejecución: el nombre del método no coincide en el cliente ---
// connection.on("vehiculoLlegado", ...) no recibe nada y no da ningún error: el servidor envía "VehiculoEnCola".
