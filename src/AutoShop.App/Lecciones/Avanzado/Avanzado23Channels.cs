using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using AutoShop.Store.Canales;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 23 · Channels: productor-consumidor en memoria
// https://www.netmentor.es/entrada/channels-memory-producer-consumer
//
// Un PRODUCTOR escribe en el canal, uno o varios CONSUMIDORES leen. Lo que aporta Channel<T> frente a una cola
// concurrente con un bucle que pregunta cada X ms: el consumidor espera con await (sin hilos bloqueados ni
// sondeos), la capacidad se puede ACOTAR (contrapresión) y el canal se CIERRA para un apagado ordenado.
//
// En el proyecto:
//   Store/Canales/ColaInspecciones     canal acotado de SolicitudInspeccion: TryEncolar (no espera), EncolarAsync
//                                      (espera hueco), Cerrar, Terminada
//   ProcesadorInspecciones             N trabajadores sobre el mismo canal; un fallo no para al trabajador
//   AutoShop.Api                       POST /inspecciones/{matricula}/cola → 202 Accepted o 503 + Retry-After;
//                                      TrabajadorInspecciones (BackgroundService) consume y el resultado va por SignalR
//
// Matices respecto al artículo:
//   - Acotado casi siempre. Un canal sin límite (CreateUnbounded) convierte un pico de carga en memoria que crece
//     sin fin: el problema aparece tarde y lejos de su causa. Con límite, el productor se entera en el momento.
//   - FullMode: Wait (aquí) no pierde nada; DropOldest/DropNewest sirven para datos que caducan (lecturas de un
//     sensor), no para inspecciones.
//   - Channel es EN MEMORIA: si el proceso se cae, lo encolado se pierde. Para trabajo que no puede perderse, una
//     cola persistente (RabbitMQ, Azure Service Bus...) o la tabla de la base de datos (patrón outbox).
// ============================================================================
public static class Avanzado23Channels
{
    private static readonly TimeSpan Trabajo = TimeSpan.FromMilliseconds(40);

    public static async Task EjecutarAsync()
    {
        await Paso1Contrapresion();
        await Paso2VariosTrabajadores();
        await Paso3FrenteAUnaColaQueSeSondea();
        await Paso4ApagadoOrdenado();
    }

    private static SolicitudInspeccion Solicitud(int i) => new($"{i:0000} BCD", [], "ana@example.com", DateTimeOffset.UtcNow);

    private static async Task Paso1Contrapresion()
    {
        Console.WriteLine("\n--- Paso 1: productor rápido, consumidor lento, cola de 5 plazas ---");
        ColaInspecciones cola = new(capacidad: 5);
        int maximoPendientes = 0;

        Task consumidor = ProcesadorInspecciones.ProcesarAsync(cola, 1, async (_, _) => await Task.Delay(Trabajo));

        Stopwatch reloj = Stopwatch.StartNew();
        for (int i = 0; i < 20; i++)
        {
            await cola.EncolarAsync(Solicitud(i));   // con la cola llena, ESPERA aquí
            maximoPendientes = Math.Max(maximoPendientes, cola.Pendientes);
        }

        TimeSpan producir = reloj.Elapsed;
        cola.Cerrar();
        await consumidor;

        Console.WriteLine($"20 solicitudes encoladas en {producir.TotalMilliseconds:F0} ms (el productor fue al ritmo del consumidor)");
        Console.WriteLine($"Máximo en cola: {maximoPendientes} de {cola.Capacidad} · total {reloj.Elapsed.TotalMilliseconds:F0} ms");
        Console.WriteLine($"TryEncolar con la cola llena devuelve false al momento: así responde la API con 503.");
    }

    private static async Task Paso2VariosTrabajadores()
    {
        Console.WriteLine("\n--- Paso 2: 20 inspecciones de 40 ms con 1 y con 4 trabajadores ---");
        foreach (int trabajadores in (int[])[1, 4])
        {
            ColaInspecciones cola = new(capacidad: 50);
            for (int i = 0; i < 20; i++)
            {
                cola.TryEncolar(Solicitud(i));
            }

            cola.Cerrar();
            Stopwatch reloj = Stopwatch.StartNew();
            await ProcesadorInspecciones.ProcesarAsync(cola, trabajadores, async (_, _) => await Task.Delay(Trabajo));
            Console.WriteLine($"{trabajadores} trabajador(es): {reloj.ElapsedMilliseconds,5} ms");
        }
    }

    private static async Task Paso3FrenteAUnaColaQueSeSondea()
    {
        Console.WriteLine("\n--- Paso 3: cuánto tarda el consumidor en enterarse de que hay trabajo ---");
        const int Muestras = 10;

        // Antes de Channels: ConcurrentQueue y un bucle que mira cada 50 ms.
        ConcurrentQueue<long> cola = new();
        using CancellationTokenSource fin = new();
        List<double> retrasosSondeo = [];
        Task sondeo = Task.Run(async () =>
        {
            while (!fin.IsCancellationRequested)
            {
                while (cola.TryDequeue(out long encolada))
                {
                    retrasosSondeo.Add(Stopwatch.GetElapsedTime(encolada).TotalMilliseconds);
                }

                await Task.Delay(50);
            }
        });

        // Con Channel: el consumidor espera con await y despierta al llegar algo.
        Channel<long> canal = Channel.CreateBounded<long>(Muestras);
        List<double> retrasosCanal = [];
        Task lector = Task.Run(async () =>
        {
            await foreach (long encolada in canal.Reader.ReadAllAsync())
            {
                retrasosCanal.Add(Stopwatch.GetElapsedTime(encolada).TotalMilliseconds);
            }
        });

        for (int i = 0; i < Muestras; i++)
        {
            cola.Enqueue(Stopwatch.GetTimestamp());
            await canal.Writer.WriteAsync(Stopwatch.GetTimestamp());
            await Task.Delay(37);   // llegadas a ritmo irregular respecto al sondeo
        }

        canal.Writer.Complete();
        await lector;
        await Task.Delay(60);
        await fin.CancelAsync();
        await sondeo;

        Console.WriteLine($"ConcurrentQueue + sondeo cada 50 ms: retraso medio {retrasosSondeo.Average(),5:F1} ms (y despierta aunque no haya nada)");
        Console.WriteLine($"Channel + await:                     retraso medio {retrasosCanal.Average(),5:F2} ms");
    }

    private static async Task Paso4ApagadoOrdenado()
    {
        Console.WriteLine("\n--- Paso 4: apagado ordenado ---");
        ColaInspecciones cola = new(capacidad: 10);
        for (int i = 0; i < 6; i++)
        {
            cola.TryEncolar(Solicitud(i));
        }

        int procesadas = 0;
        Task trabajadores = ProcesadorInspecciones.ProcesarAsync(cola, 2, async (_, _) =>
        {
            await Task.Delay(Trabajo);
            Interlocked.Increment(ref procesadas);
        });

        cola.Cerrar();   // lo que hace TrabajadorInspecciones.StopAsync al parar la API
        Console.WriteLine($"Cerrada con {cola.Pendientes} pendientes · ¿acepta más? {cola.TryEncolar(Solicitud(99))}");
        await trabajadores;
        Console.WriteLine($"Procesadas: {procesadas} de 6 · Terminada: {cola.Terminada.IsCompletedSuccessfully}");
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 23)
// ============================================================================

// --- 1 · CS1061: un ChannelWriter no sabe leer (escritor y lector son tipos distintos: se reparte cada uno a quien
//     le toca, y el compilador impide que un productor consuma) ---
// static async Task Leer(ChannelWriter<int> escritor) { int x = await escritor.ReadAsync(); }

// --- 2 · CS8411: un ChannelReader no es IAsyncEnumerable; se recorre con ReadAllAsync() ---
// await foreach (int x in lector) { }

// --- 3 · CA2012: WriteAsync devuelve un ValueTask (lección 22): descartarlo pierde la contrapresión ---
// escritor.WriteAsync(1);
