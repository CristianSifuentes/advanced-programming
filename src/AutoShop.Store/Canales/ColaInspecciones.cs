using System.Threading.Channels;

namespace AutoShop.Store.Canales;

// ============================================================================
// Avanzado 23 · Channels: productor-consumidor en memoria.
// https://www.netmentor.es/entrada/channels-memory-producer-consumer
//
// Hasta ahora una inspección pedida por la API se hacía DENTRO de la petición: el cliente esperaba a la
// inspección, al guardado y al aviso. Ahora la API solo ENCOLA la solicitud (202 Accepted) y unos trabajadores en
// segundo plano las van sacando. El resultado llega a las pantallas por SignalR (lección 15), como antes.
//
// Channel<T> es la cola pensada para esto, frente a ConcurrentQueue + bucle con Task.Delay o BlockingCollection:
//   - El consumidor ESPERA sin bloquear un hilo (await, lección 19) hasta que hay algo: sin sondeos, sin latencia.
//   - ACOTADO (bounded): con la cola llena, el productor espera (WriteAsync) o se le dice que no (TryWrite).
//     Eso es CONTRAPRESIÓN: si llegan más inspecciones de las que el taller puede hacer, la memoria no crece sin
//     fin; la API responde 503 y el cliente reintenta más tarde.
//   - Se CIERRA (Complete): los consumidores terminan lo pendiente y salen del bucle. Apagado ordenado.
// ============================================================================
public sealed record SolicitudInspeccion(string Matricula, IReadOnlyList<string> Defectos, string Email, DateTimeOffset Recibida);

public sealed class ColaInspecciones
{
    private readonly Channel<SolicitudInspeccion> _canal;

    public ColaInspecciones(int capacidad)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacidad);
        Capacidad = capacidad;
        _canal = Channel.CreateBounded<SolicitudInspeccion>(new BoundedChannelOptions(capacidad)
        {
            FullMode = BoundedChannelFullMode.Wait,   // llena: WriteAsync espera y TryWrite devuelve false (nada se pierde)
            SingleReader = false,                     // varios trabajadores leen a la vez
            SingleWriter = false,                     // varias peticiones HTTP escriben a la vez
        });
    }

    public int Capacidad { get; }

    public int Pendientes => _canal.Reader.Count;

    // Para quien NO puede esperar (una petición HTTP): si está llena, false al momento.
    public bool TryEncolar(SolicitudInspeccion solicitud) => _canal.Writer.TryWrite(solicitud);

    // Para un productor que SÍ puede esperar (una importación por lotes): espera a que haya hueco. ValueTask
    // (lección 22): casi siempre hay hueco y termina en el acto. Lanza ChannelClosedException si ya se cerró.
    public ValueTask EncolarAsync(SolicitudInspeccion solicitud, CancellationToken cancelacion = default) =>
        _canal.Writer.WriteAsync(solicitud, cancelacion);

    // No se aceptan más; lo que ya está dentro se sigue procesando.
    public void Cerrar() => _canal.Writer.TryComplete();

    // Termina cuando la cola está cerrada Y vacía.
    public Task Terminada => _canal.Reader.Completion;

    public IAsyncEnumerable<SolicitudInspeccion> LeerTodasAsync(CancellationToken cancelacion = default) =>
        _canal.Reader.ReadAllAsync(cancelacion);
}

// Los consumidores: N trabajadores leyendo del MISMO canal. Cada solicitud la recibe uno solo.
public static class ProcesadorInspecciones
{
    // Termina cuando la cola se cierra y se vacía (o al cancelar). Un fallo al procesar UNA solicitud no para al
    // trabajador: se informa con alFallar y sigue con la siguiente (un vehículo raro no debe parar el taller).
    public static Task ProcesarAsync(
        ColaInspecciones cola,
        int trabajadores,
        Func<SolicitudInspeccion, CancellationToken, Task> procesar,
        Action<SolicitudInspeccion, Exception>? alFallar = null,
        CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(cola);
        ArgumentNullException.ThrowIfNull(procesar);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(trabajadores);

        return Task.WhenAll(Enumerable.Range(0, trabajadores).Select(_ => TrabajarAsync()));

        async Task TrabajarAsync()
        {
            await foreach (SolicitudInspeccion solicitud in cola.LeerTodasAsync(cancelacion).ConfigureAwait(false))
            {
                try
                {
                    await procesar(solicitud, cancelacion).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancelacion.IsCancellationRequested)
                {
                    alFallar?.Invoke(solicitud, ex);
                }
            }
        }
    }
}
