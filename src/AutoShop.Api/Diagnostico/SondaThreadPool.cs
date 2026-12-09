using System.Diagnostics;

namespace AutoShop.Api.Diagnostico;

// ============================================================================
// Avanzado 19 · Thread pool starvation. https://www.netmentor.es/entrada/thread-pool-starvation
//
// ASP.NET Core atiende cada petición en un hilo del THREAD POOL. Si el código bloquea ese hilo esperando algo
// asíncrono (.Result, .Wait(), GetAwaiter().GetResult(), Thread.Sleep), el hilo no hace nada pero tampoco vuelve
// al pool. Con suficientes peticiones a la vez el pool se queda sin hilos libres: las peticiones nuevas, y las
// CONTINUACIONES de las que ya esperaban, se quedan en cola. El pool inyecta hilos nuevos poco a poco (para no
// crear miles), así que la API no se cae: se vuelve lentísima con la CPU casi ociosa. Ese es el síntoma.
//
// Cómo se ve desde dentro: el tiempo entre ENCOLAR un trabajo en el pool y que EMPIECE. En un pool sano son
// microsegundos; en uno hambriento, cientos de milisegundos o segundos. Es lo que mide esta sonda (la misma idea
// que el contador "ThreadPool Queue Length" de dotnet-counters, pero con el efecto que nota el usuario: la espera).
// ============================================================================
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<EstadoThreadPool>))]
public enum EstadoThreadPool
{
    Sano,
    Lento,
    Hambriento,
}

public sealed record MedicionThreadPool(TimeSpan Espera, int Hilos, long Pendientes, EstadoThreadPool Estado);

public static class ThreadPoolDiagnostico
{
    public static readonly TimeSpan UmbralLento = TimeSpan.FromMilliseconds(50);
    public static readonly TimeSpan UmbralHambriento = TimeSpan.FromMilliseconds(500);

    public static EstadoThreadPool Clasificar(TimeSpan espera) =>
        espera < UmbralLento ? EstadoThreadPool.Sano
        : espera < UmbralHambriento ? EstadoThreadPool.Lento
        : EstadoThreadPool.Hambriento;

    // Encola un trabajo vacío y mide cuánto tarda en empezar.
    //   - preferLocal: false → a la cola GLOBAL, la misma en la que esperan las peticiones nuevas (si se llama desde
    //     un hilo del pool, la cola local de ese hilo se saltaría la fila y mediría otra cosa).
    //   - UnsafeQueueUserWorkItem: no copia el ExecutionContext (no hace falta para un trabajo vacío).
    //   - RunContinuationsAsynchronously: quien espera la medición no se ejecuta DENTRO del trabajo medido.
    public static async Task<MedicionThreadPool> MedirAsync(CancellationToken cancelacion = default)
    {
        TaskCompletionSource<TimeSpan> empezo = new(TaskCreationOptions.RunContinuationsAsynchronously);
        long encolado = Stopwatch.GetTimestamp();
        ThreadPool.UnsafeQueueUserWorkItem(
            static estado => estado.Empezo.TrySetResult(Stopwatch.GetElapsedTime(estado.Encolado)),
            (Empezo: empezo, Encolado: encolado),
            preferLocal: false);

        TimeSpan espera = await empezo.Task.WaitAsync(cancelacion).ConfigureAwait(false);
        return Crear(espera);
    }

    // La misma medición para un hilo DEDICADO (la sonda): espera bloqueando, sin continuaciones. MedirAsync necesita
    // un hilo del pool para continuar tras el await; con el pool hambriento, el resultado llegaría tarde.
    public static MedicionThreadPool MedirBloqueando(CancellationToken cancelacion = default)
    {
        Medida medida = new();
        ThreadPool.UnsafeQueueUserWorkItem(static m => m.Marcar(), medida, preferLocal: false);
        medida.Empezo.Wait(cancelacion);
        return Crear(medida.Espera);
    }

    private static MedicionThreadPool Crear(TimeSpan espera) =>
        new(espera, ThreadPool.ThreadCount, ThreadPool.PendingWorkItemCount, Clasificar(espera));

    private sealed class Medida
    {
        private readonly long _encolado = Stopwatch.GetTimestamp();

        public ManualResetEventSlim Empezo { get; } = new();

        public TimeSpan Espera { get; private set; }

        public void Marcar()
        {
            Espera = Stopwatch.GetElapsedTime(_encolado);
            Empezo.Set();   // Set después de escribir Espera: quien espera ve el valor (Set es una barrera de memoria)
        }
    }
}

// La sonda en la API: mide cada segundo, guarda la última medición y avisa en los logs (lección 17) cuando el pool
// no está sano. Un aviso así en producción apunta directamente a buscar bloqueos síncronos, en vez de a "el servidor
// va lento, pongamos más máquinas".
//
// El bucle corre en un hilo PROPIO (LongRunning), no en el pool: con un PeriodicTimer y await, cada vuelta del bucle
// sería una continuación más en la cola del pool, y justo cuando hay hambre la sonda se quedaría esperando con las
// peticiones y no avisaría hasta que pasara. En su propio hilo puede bloquear sin quitarle hilos a nadie.
public sealed partial class SondaThreadPool(ILogger<SondaThreadPool> registro) : BackgroundService
{
    private readonly Func<CancellationToken, MedicionThreadPool> _medir = ThreadPoolDiagnostico.MedirBloqueando;
    private MedicionThreadPool? _ultima;

    // Para los tests: una medición controlada en vez del pool real.
    internal SondaThreadPool(ILogger<SondaThreadPool> registro, Func<CancellationToken, MedicionThreadPool> medir)
        : this(registro) => _medir = medir;

    public static readonly TimeSpan Periodo = TimeSpan.FromSeconds(1);

    public MedicionThreadPool? Ultima => Volatile.Read(ref _ultima);

    // Síncrono a propósito: se llama desde el hilo de la sonda, que puede bloquear (ver arriba).
    public MedicionThreadPool Comprobar(CancellationToken cancelacion = default)
    {
        MedicionThreadPool medicion = _medir(cancelacion);
        Volatile.Write(ref _ultima, medicion);
        if (medicion.Estado != EstadoThreadPool.Sano)
        {
            PoolNoSano(registro, medicion.Estado, medicion.Espera.TotalMilliseconds, medicion.Hilos, medicion.Pendientes);
        }

        return medicion;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Factory.StartNew(() => Vigilar(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private void Vigilar(CancellationToken parar)
    {
        try
        {
            do
            {
                Comprobar(parar);
            }
            while (!parar.WaitHandle.WaitOne(Periodo));
        }
        catch (OperationCanceledException) when (parar.IsCancellationRequested)
        {
            // La aplicación se está parando.
        }
    }

    [LoggerMessage(EventId = 1101, Level = LogLevel.Warning,
        Message = "Thread pool {Estado}: un trabajo esperó {EsperaMs:F0} ms para empezar ({Hilos} hilos, {Pendientes} en cola). ¿Hay código síncrono bloqueando (.Result, .Wait())?")]
    private static partial void PoolNoSano(ILogger registro, EstadoThreadPool estado, double esperaMs, int hilos, long pendientes);
}
