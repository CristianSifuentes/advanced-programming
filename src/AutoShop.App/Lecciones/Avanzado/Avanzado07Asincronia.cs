using System.Diagnostics;
using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 07 · Programación asíncrona
// https://www.netmentor.es/entrada/programacion-asincrona
//
// async / await no crea hilos: permite que un método se SUSPENDA mientras espera (red, disco, base de datos) y
// devuelva el hilo a quien lo llamó. Cuando la espera termina, el resto del método (la "continuación") se ejecuta,
// normalmente en un hilo del thread pool. El compilador convierte el método en una máquina de estados.
//
// En el proyecto (todo cambió a asíncrono):
//   IRepositorioVehiculos / INotificador      Task + CancellationToken
//   RepositorioVehiculosMySql                 OpenAsync, ExecuteReaderAsync, ReadAsync, await using
//   RepositorioVehiculosEnMemoria             Task.FromResult / Task.CompletedTask (no hay nada que esperar)
//   ServicioInspeccion                        InspeccionarAsync e InspeccionarVariasAsync (WhenAll + SemaphoreSlim)
//   RepositorioConLatencia                    decorador con Task.Delay para simular la red
//
// Matices respecto al artículo:
//   - "Asíncrono" no es "en paralelo": una sola tarea asíncrona no va más rápido. La ganancia aparece al SOLAPAR
//     esperas (paso 2) o al atender más peticiones con los mismos hilos (lección 24).
//   - Task.Run no convierte código en asíncrono: lo manda a otro hilo. Sirve para trabajo de CPU, no para E/S.
//   - Nunca .Result ni .Wait() sobre un Task en código asíncrono (lección 19).
// ============================================================================
public static class Avanzado07Asincronia
{
    private static readonly TimeSpan Latencia = TimeSpan.FromMilliseconds(100);
    private static readonly string[] Matriculas = ["1111 BCD", "2222 BCD", "3333 BCD", "4444 BCD", "5555 BCD", "6666 BCD"];

    public static async Task EjecutarAsync()
    {
        await Paso1QuePasaEnUnAwait();
        await Paso2SecuencialFrenteAWhenAll();
        await Paso3Cancelacion();
        await Paso4ExcepcionesConWhenAll();
        Paso5AsyncVoid();
    }

    private static (RepositorioConLatencia Repositorio, ServicioInspeccion Servicio) Montar()
    {
        RepositorioVehiculosEnMemoria memoria = new();
        foreach (string matricula in Matriculas)
        {
            memoria.Registrar(matricula, new Coche("Seat", $"León {matricula[..4]}", 220m, 4, 150m, "Gasolina", "Delantera"));
        }

        RepositorioConLatencia lento = new(memoria, Latencia);
        return (lento, new ServicioInspeccion(lento, new NotificadorSilencioso(), TimeProvider.System));
    }

    // Paso 1: el hilo antes y después de un await.
    private static async Task Paso1QuePasaEnUnAwait()
    {
        Console.WriteLine("\n--- Paso 1: qué pasa en un await ---");
        Console.WriteLine($"Antes del await: hilo {Environment.CurrentManagedThreadId}");
        Task espera = Task.Delay(Latencia);
        Console.WriteLine($"Task.Delay devuelto al momento: IsCompleted = {espera.IsCompleted} (el método sigue mientras tanto)");
        await espera;
        Console.WriteLine($"Después del await: hilo {Environment.CurrentManagedThreadId} (en consola no hay contexto de sincronización: sigue en el pool)");

        Task<VehiculoMotorizado?> yaHecho = new RepositorioVehiculosEnMemoria().BuscarAsync("1234 BCD");
        Console.WriteLine($"Repositorio en memoria: el Task ya está completado = {yaHecho.IsCompletedSuccessfully}: await no suspende nada");
    }

    // Paso 2: seis inspecciones de 2 esperas de 100 ms cada una.
    private static async Task Paso2SecuencialFrenteAWhenAll()
    {
        Console.WriteLine("\n--- Paso 2: secuencial frente a Task.WhenAll ---");
        Inspector inspector = new(ReglasInspeccion.Basicas);

        (_, ServicioInspeccion servicio) = Montar();
        long inicio = Stopwatch.GetTimestamp();
        foreach (string matricula in Matriculas)
        {
            await servicio.InspeccionarAsync(matricula, inspector, "dueno@example.com");   // una detrás de otra
        }
        Console.WriteLine($"Secuencial:        {Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,5:F0} ms (≈ 6 × 200)");

        (RepositorioConLatencia lento, ServicioInspeccion paralelo) = Montar();
        inicio = Stopwatch.GetTimestamp();
        IReadOnlyList<InformeInspeccion> informes = await paralelo.InspeccionarVariasAsync(Matriculas, inspector, "dueno@example.com", maximoEnParalelo: 3);
        Console.WriteLine($"WhenAll (máx. 3):  {Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,5:F0} ms (≈ 2 tandas × 200) · a la vez como mucho: {lento.MaximoEnCurso}");
        Console.WriteLine($"Orden de los informes = orden de entrada: {string.Join(", ", informes.Select(i => i.Matricula))}");
    }

    // Paso 3: cancelar. El token viaja por todas las llamadas hasta la espera de verdad.
    private static async Task Paso3Cancelacion()
    {
        Console.WriteLine("\n--- Paso 3: cancelación ---");
        (_, ServicioInspeccion servicio) = Montar();
        using CancellationTokenSource limite = new(TimeSpan.FromMilliseconds(250));   // se cancela sola a los 250 ms

        long inicio = Stopwatch.GetTimestamp();
        try
        {
            await servicio.InspeccionarVariasAsync(Matriculas, new Inspector(), "dueno@example.com", maximoEnParalelo: 1, limite.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Cancelado a los {Stopwatch.GetElapsedTime(inicio).TotalMilliseconds:F0} ms: no se espera a que terminen las seis.");
        }
    }

    // Paso 4: si varias fallan, await relanza solo la PRIMERA; las demás están en task.Exception.
    private static async Task Paso4ExcepcionesConWhenAll()
    {
        Console.WriteLine("\n--- Paso 4: excepciones con WhenAll ---");
        (_, ServicioInspeccion servicio) = Montar();
        Inspector inspector = new();
        Task<InformeInspeccion[]> todas = Task.WhenAll(
            servicio.InspeccionarAsync("1111 BCD", inspector, "dueno@example.com"),
            servicio.InspeccionarAsync("0000 XXX", inspector, "dueno@example.com"),
            servicio.InspeccionarAsync("9999 ZZZ", inspector, "dueno@example.com"));
        try
        {
            await todas;
        }
        catch (VehiculoNoEncontradoException ex)
        {
            Console.WriteLine($"await relanza una: {ex.Message}");
            Console.WriteLine($"todas.Exception (AggregateException) las tiene todas: {todas.Exception?.InnerExceptions.Count}");
        }
        // Ojo: si el Task de WhenAll se espera DENTRO de otro método async (como InspeccionarVariasAsync), ese
        // método falla solo con la primera: las demás se pierden salvo que se recojan antes de relanzar.
    }

    // Paso 5: async void solo para manejadores de eventos. Su excepción no se puede capturar con try/catch.
    private static void Paso5AsyncVoid()
    {
        Console.WriteLine("\n--- Paso 5: async void ---");
        Console.WriteLine("Un método 'async void' no devuelve Task: quien lo llama no puede esperarlo ni capturar sus excepciones,");
        Console.WriteLine("que van directamente al contexto y en una consola TERMINAN el proceso. Solo tiene sentido en manejadores de");
        Console.WriteLine("eventos (lección 2), y ahí con su propio try/catch. Para todo lo demás: async Task.");
    }

    private sealed class NotificadorSilencioso : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 07)
// ============================================================================

// --- 1 · CS4032: await solo dentro de un método async ---
// static int Contar() { await Task.Delay(1); return 1; }

// --- 2 · CS1988: un método async no puede tener parámetros ref, in ni out ---
// static async Task<bool> TryBuscarAsync(string m, out VehiculoMotorizado? v) { v = null; await Task.Yield(); return false; }

// --- 3 · async sin ningún await ---
// static async Task<int> Uno() => 1;
// Compila (en C# 15 ya no hay aviso CS1998), pero crea una máquina de estados para nada.
// Mejor quitar async y devolver Task.FromResult(1), como el repositorio en memoria.

// --- 4 · CS4014 (aviso, aquí error por TreatWarningsAsErrors): llamar a un método asíncrono sin await ---
// ServicioInspeccion s = null!; s.InspeccionarAsync("1234 BCD", [], "a@example.com");
// La tarea queda "suelta": nadie espera su resultado ni ve sus excepciones.
