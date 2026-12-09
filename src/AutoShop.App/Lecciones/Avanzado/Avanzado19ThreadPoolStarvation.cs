using System.Diagnostics;
using AutoShop.Api.Diagnostico;
using AutoShop.Store;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 19 · Thread pool starvation
// https://www.netmentor.es/entrada/thread-pool-starvation
//
// La misma carga, 100 "peticiones" que buscan un vehículo en un repositorio con 100 ms de latencia (lección 7),
// escrita de dos formas:
//   - SÍNCRONO SOBRE ASÍNCRONO: repositorio.BuscarAsync(...).GetAwaiter().GetResult() → cada petición ocupa un
//     hilo del pool 100 ms sin hacer nada. Con más peticiones que hilos, el resto espera en cola.
//   - ASÍNCRONO DE PRINCIPIO A FIN: await → durante la espera el hilo vuelve al pool y atiende a otra.
// Mientras tanto, la SONDA (AutoShop.Api/Diagnostico) mide cuánto tarda en empezar un trabajo encolado.
//
// En el proyecto:
//   ThreadPoolDiagnostico              espera de la cola global del pool → Sano / Lento / Hambriento
//   SondaThreadPool                    BackgroundService de la API, en su propio hilo: mide cada segundo y avisa con
//                                      un log (EventId 1101)
//   GET /diagnostico/threadpool        el estado en el momento, para alertas y balanceadores
//   TallerEnVivo (lección 15)          ya usaba SemaphoreSlim.WaitAsync y no lock + .Wait(): nunca bloquea un hilo
//
// Matices respecto al artículo:
//   - ThreadPool.SetMinThreads(500, ...) "lo arregla" creando hilos de golpe: cada hilo cuesta memoria (pila de ~1 MB)
//     y cambios de contexto. Es una venda para ganar tiempo, no la solución. La solución es no bloquear.
//   - Desde .NET 6 el pool detecta los bloqueos en Task.Wait/.Result e inyecta hilos más deprisa: el efecto es menor
//     que en .NET Framework, pero sigue ahí (lo mide el paso 2). Thread.Sleep o un lock largo ni siquiera se detectan.
//   - El síntoma típico: la API va lentísima con la CPU baja. Si la CPU está al 100 %, el problema es otro.
// ============================================================================
public static class Avanzado19ThreadPoolStarvation
{
    private const int Peticiones = 100;
    private static readonly TimeSpan Latencia = TimeSpan.FromMilliseconds(100);

    public static async Task EjecutarAsync()
    {
        Console.WriteLine($"Procesadores: {Environment.ProcessorCount} · mínimo de hilos del pool: {MinimoDeHilos()} · hilos ahora: {ThreadPool.ThreadCount}");
        await Paso1PoolSano();
        await Paso2SincronoSobreAsincrono();
        await Paso3AsincronoDePrincipioAFin();
    }

    private static int MinimoDeHilos()
    {
        ThreadPool.GetMinThreads(out int trabajadores, out _);
        return trabajadores;
    }

    private static async Task Paso1PoolSano()
    {
        Console.WriteLine("\n--- Paso 1: un pool sano ---");
        MedicionThreadPool medicion = await ThreadPoolDiagnostico.MedirAsync();
        Console.WriteLine($"Un trabajo encolado empezó en {medicion.Espera.TotalMilliseconds:F2} ms → {medicion.Estado}");
    }

    private static async Task Paso2SincronoSobreAsincrono()
    {
        Console.WriteLine($"\n--- Paso 2: {Peticiones} peticiones con .GetAwaiter().GetResult() ---");
        IRepositorioVehiculos repositorio = Montar();
        await MedirCargaAsync(() => Task.Run(() =>
        {
            // ❌ Bloquea el hilo del pool mientras "llega la base de datos".
            VehiculoMotorizado? vehiculo = repositorio.BuscarAsync("1234 BCD").GetAwaiter().GetResult();
            return vehiculo is not null;
        }));
    }

    private static async Task Paso3AsincronoDePrincipioAFin()
    {
        Console.WriteLine($"\n--- Paso 3: las mismas {Peticiones} peticiones con await ---");
        IRepositorioVehiculos repositorio = Montar();
        await MedirCargaAsync(() => Task.Run(async () =>
        {
            // ✅ Durante la espera el hilo vuelve al pool.
            VehiculoMotorizado? vehiculo = await repositorio.BuscarAsync("1234 BCD");
            return vehiculo is not null;
        }));
    }

    private static IRepositorioVehiculos Montar()
    {
        RepositorioVehiculosEnMemoria memoria = new();
        memoria.Registrar("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        return new RepositorioConLatencia(memoria, Latencia);
    }

    // Lanza la carga y, a la vez, mide el pool cada 50 ms: la peor espera es lo que notaría una petición NUEVA que
    // llegase en ese momento.
    private static async Task MedirCargaAsync(Func<Task<bool>> peticion)
    {
        int hilosAntes = ThreadPool.ThreadCount;
        using Muestreador muestreo = new();

        Stopwatch reloj = Stopwatch.StartNew();
        bool[] resultados = await Task.WhenAll(Enumerable.Range(0, Peticiones).Select(_ => peticion()));
        reloj.Stop();
        MedicionThreadPool peor = muestreo.Terminar();

        Console.WriteLine($"{resultados.Count(r => r)} peticiones en {reloj.ElapsedMilliseconds} ms (ideal: ~{Latencia.TotalMilliseconds:F0} ms, todas a la vez)");
        Console.WriteLine($"Hilos del pool: {hilosAntes} → {ThreadPool.ThreadCount}");
        Console.WriteLine($"Peor espera para empezar un trabajo nuevo: {peor.Espera.TotalMilliseconds:F0} ms → {peor.Estado}");
    }

    // El muestreo corre en un hilo PROPIO, no en el pool: si dependiera del pool, el hambre que quiere medir
    // también lo dejaría a él esperando en la cola, y no mediría nada hasta que pasara (la primera versión de esta
    // demo cayó justo en eso). En este hilo dedicado sí se puede bloquear: no le quita hilos a nadie.
    private sealed class Muestreador : IDisposable
    {
        private readonly Thread _hilo;
        private volatile bool _fin;
        private MedicionThreadPool? _peor;

        public Muestreador()
        {
            _hilo = new Thread(Muestrear) { IsBackground = true, Name = "Muestreo del thread pool" };
            _hilo.Start();
        }

        private void Muestrear()
        {
            while (!_fin)
            {
                MedicionThreadPool medicion = ThreadPoolDiagnostico.MedirBloqueando();
                if (_peor is null || medicion.Espera > _peor.Espera)
                {
                    _peor = medicion;
                }

                Thread.Sleep(50);
            }
        }

        public MedicionThreadPool Terminar()
        {
            _fin = true;
            _hilo.Join();
            return _peor!;
        }

        public void Dispose()
        {
            _fin = true;
        }
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 19)
// El hambre del thread pool NO es un error de compilación: el código bloqueante compila y "funciona" con poca carga.
// Lo que sí avisa el compilador son algunas formas de llegar a él:
// ============================================================================

// --- 1 · CS4032: 'await' en un método que no es async (la tentación: cambiarlo por .Result en vez de hacerlo async) ---
// static VehiculoMotorizado? Buscar(IRepositorioVehiculos r) => await r.BuscarAsync("1234 BCD");

// --- 2 · CS1996: 'await' dentro de un lock (el lock es de un hilo; tras el await se continúa en otro) ---
// lock (candado) { await Task.Delay(10); }
// (Solución, como TallerEnVivo: SemaphoreSlim y await semaforo.WaitAsync().)

// --- 3 · CS4014: llamar a un método async sin await ni guardar el Task ("fire and forget" accidental) ---
// static async Task Inspeccionar(IRepositorioVehiculos r) { r.BuscarAsync("1234 BCD"); await Task.Yield(); }
