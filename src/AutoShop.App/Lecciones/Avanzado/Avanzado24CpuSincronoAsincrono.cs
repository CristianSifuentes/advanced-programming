using System.Diagnostics;
using AutoShop.Api.Diagnostico;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 24 · Qué hace la CPU con código síncrono y asíncrono
// https://www.netmentor.es/entrada/what-happens-CPU-sync-async
//
// El artículo lo explica sin medirlo: una petición pasa casi todo su tiempo ESPERANDO (base de datos, red), y
// mientras espera no usa CPU. Con código síncrono el hilo se queda parado esperando; con async el hilo vuelve al
// pool (el sistema operativo avisa al terminar: epoll en Linux, kqueue en macOS, IOCP en Windows) y otro hilo
// cualquiera continúa. Aquí se MIDE, con un servidor Kestrel de verdad y 200 peticiones a la vez:
//
//   E/S bloqueando     Thread.Sleep(100)         como una consulta a la base de datos síncrona
//   E/S asíncrona      await Task.Delay(100)     como la misma consulta con await
//   CPU síncrona       5 ms de cálculo           un trabajo que de verdad necesita el procesador
//   CPU "asíncrona"    await Task.Run(cálculo)   lo mismo, envuelto en async
//
// Para cada una: tiempo total, peticiones por segundo, CPU gastada y hilos (InstantaneaProceso, de la API).
//
// Conclusiones (y matices respecto al artículo):
//   - Async no hace la CPU más rápida: el cálculo tarda lo mismo, y envuelto en Task.Run gasta un poco MÁS (un
//     salto de hilo más). En ASP.NET Core no hay hilo de interfaz que liberar: Task.Run en un endpoint no aporta.
//   - Lo que async ahorra son HILOS mientras se espera: muchos menos hilos, menos CPU (crear hilos y cambiar entre
//     ellos también cuesta) y la carga termina a la velocidad de la espera, no a la de la inyección de hilos (lección 19).
//   - Por eso un servidor pequeño atiende mucho tráfico: la CPU de una petición son microsegundos o pocos
//     milisegundos; el resto es espera. Si la CPU sí está al 100 %, el problema es otro (algoritmo, serialización...)
//     y async no lo arregla.
// ============================================================================
public static class Avanzado24CpuSincronoAsincrono
{
    private const int Peticiones = 200;
    private static readonly TimeSpan Espera = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Calculo = TimeSpan.FromMilliseconds(5);

    public static async Task EjecutarAsync()
    {
        await using WebApplication servidor = CrearServidor();
        await servidor.StartAsync();
        Uri direccion = new(servidor.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.First());
        using HttpClient cliente = new() { BaseAddress = direccion, Timeout = TimeSpan.FromMinutes(2) };
        await cliente.GetStringAsync("/es-asincrona");   // calentar: JIT, conexión

        Console.WriteLine($"{Environment.ProcessorCount} núcleos · {Peticiones} peticiones a la vez · espera {Espera.TotalMilliseconds:F0} ms · cálculo {Calculo.TotalMilliseconds:F0} ms");
        Console.WriteLine($"\n{"Escenario",-18} {"Tiempo",8} {"Pet/s",7} {"CPU",8} {"CPU %",6} {"Hilos pool",12} {"Hilos proceso",14}");

        // Primero la asíncrona: los hilos que cree el escenario bloqueante se quedarían en el pool un rato.
        await MedirAsync(cliente, "E/S asíncrona", "/es-asincrona");
        await MedirAsync(cliente, "E/S bloqueando", "/es-bloqueando");
        await MedirAsync(cliente, "CPU síncrona", "/cpu-sincrona");
        await MedirAsync(cliente, "CPU \"asíncrona\"", "/cpu-asincrona");

        Console.WriteLine("""

            Cómo leerlo:
              · E/S: la asíncrona termina en lo que dura la espera (~100 ms) con unos pocos hilos. La bloqueante necesita
                un hilo por petición esperando, tarda mucho más mientras el pool los crea y gasta MÁS CPU, no menos:
                crear hilos y cambiar entre ellos también es trabajo. Esperar con await cuesta casi nada.
              · CPU: aquí la CPU es el límite. Async no la hace más rápida; Task.Run solo añade un salto de hilo.
            """);
        await servidor.StopAsync();
    }

    private static WebApplication CrearServidor()
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        WebApplication app = builder.Build();

        app.MapGet("/es-bloqueando", () =>
        {
            Thread.Sleep(Espera);   // ❌ el hilo se queda parado mientras "llega la respuesta"
            return "ok";
        });
        app.MapGet("/es-asincrona", async () =>
        {
            await Task.Delay(Espera);   // ✅ el hilo vuelve al pool; un temporizador avisa al terminar
            return "ok";
        });
        app.MapGet("/cpu-sincrona", () => Calcular());
        app.MapGet("/cpu-asincrona", async () => await Task.Run(Calcular));   // ❌ en un servidor, solo un salto de hilo más
        return app;
    }

    // Trabajo de CPU real durante 'Calculo' (no Thread.Sleep: eso sería esperar).
    private static string Calcular()
    {
        Stopwatch reloj = Stopwatch.StartNew();
        double x = 0;
        while (reloj.Elapsed < Calculo)
        {
            x += Math.Sqrt(x + 1);
        }

        return x > 0 ? "ok" : "?";
    }

    private static async Task MedirAsync(HttpClient cliente, string escenario, string ruta)
    {
        InstantaneaProceso antes = InstantaneaProceso.Tomar();
        using Muestreo muestreo = new();
        Stopwatch reloj = Stopwatch.StartNew();

        await Task.WhenAll(Enumerable.Range(0, Peticiones).Select(_ => cliente.GetStringAsync(ruta)));

        TimeSpan tiempo = reloj.Elapsed;
        (int maxPool, int maxProceso) = muestreo.Terminar();
        InstantaneaProceso despues = InstantaneaProceso.Tomar();

        Console.WriteLine(
            $"{escenario,-18} {tiempo.TotalMilliseconds,6:F0} ms {Peticiones / tiempo.TotalSeconds,7:F0} {(despues.Cpu - antes.Cpu).TotalMilliseconds,5:F0} ms " +
            $"{despues.PorcentajeCpuDesde(antes, tiempo),5:F0}% {antes.HilosPool,4} → {maxPool,-5} {antes.HilosProceso,5} → {maxProceso,-5}");
    }

    // Toma fotos cada 10 ms desde un hilo PROPIO (lección 19: si muestreara desde el pool, el hambre lo pararía).
    private sealed class Muestreo : IDisposable
    {
        private readonly Thread _hilo;
        private volatile bool _fin;
        private int _maxPool;
        private int _maxProceso;

        public Muestreo()
        {
            _hilo = new Thread(() =>
            {
                while (!_fin)
                {
                    InstantaneaProceso foto = InstantaneaProceso.Tomar();
                    _maxPool = Math.Max(_maxPool, foto.HilosPool);
                    _maxProceso = Math.Max(_maxProceso, foto.HilosProceso);
                    Thread.Sleep(10);
                }
            }) { IsBackground = true, Name = "Muestreo de CPU" };
            _hilo.Start();
        }

        public (int Pool, int Proceso) Terminar()
        {
            _fin = true;
            _hilo.Join();
            return (_maxPool, _maxProceso);
        }

        public void Dispose() => _fin = true;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 24)
// Ni bloquear ni envolver en Task.Run son errores de compilación: por eso hay que MEDIR. Lo que el compilador sí ve:
// ============================================================================

// --- 1 · CS4014: Task.Run sin await: el cálculo sigue en otro hilo y nadie espera su resultado ni sus errores ---
// static async Task Procesar() { Task.Run(() => 1 + 1); await Task.Yield(); }
