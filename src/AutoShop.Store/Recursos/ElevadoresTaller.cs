namespace AutoShop.Store.Recursos;

// ============================================================================
// Avanzado 11 · IDisposable como "devolver lo que se tomó prestado".
// https://www.netmentor.es/entrada/implementar-idisposable
//
// El taller tiene pocos elevadores. Quien sube un coche RESERVA uno y tiene que devolverlo al terminar, también
// si la reparación lanza una excepción. Eso es exactamente lo que garantiza 'using' (un try/finally que llama a
// Dispose): la reserva ES el recurso, y liberarla es Dispose.
//
//   using ReservaElevador reserva = await elevadores.ReservarAsync();
//   ...trabajo...                                    ← pase lo que pase aquí,
//                                                    ← al salir del bloque el elevador vuelve a estar libre
//
// ElevadoresTaller también es IDisposable: es DUEÑO de un SemaphoreSlim (que puede crear un WaitHandle del
// sistema operativo). La regla: si un campo tuyo es IDisposable y lo creaste tú, tu clase también lo es.
// ============================================================================
public sealed class ElevadoresTaller : IDisposable
{
    private readonly SemaphoreSlim _libres;
    private bool _liberado;

    public ElevadoresTaller(int elevadores)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(elevadores);
        Total = elevadores;
        _libres = new SemaphoreSlim(elevadores, elevadores);
    }

    public int Total { get; }

    public int Libres
    {
        get
        {
            ObjectDisposedException.ThrowIf(_liberado, this);
            return _libres.CurrentCount;
        }
    }

    // Espera (sin bloquear el hilo) a que haya un elevador libre.
    public async Task<ReservaElevador> ReservarAsync(CancellationToken cancelacion = default)
    {
        ObjectDisposedException.ThrowIf(_liberado, this);
        await _libres.WaitAsync(cancelacion);
        return new ReservaElevador(this);
    }

    // Sin esperar: Try devuelve false si están todos ocupados (patrón Try del curso intermedio).
    public bool TryReservar(out ReservaElevador? reserva)
    {
        ObjectDisposedException.ThrowIf(_liberado, this);
        reserva = _libres.Wait(TimeSpan.Zero) ? new ReservaElevador(this) : null;
        return reserva is not null;
    }

    internal void Devolver()
    {
        if (!_liberado)   // si el taller ya cerró no hay a quién devolver: no es un error
        {
            _libres.Release();
        }
    }

    // Clase SELLADA y solo con recursos administrados: Dispose simple, sin Dispose(bool) ni finalizador.
    // Idempotente: llamar dos veces no falla (las guías de .NET lo exigen; 'using' + un Dispose manual es común).
    public void Dispose()
    {
        if (_liberado)
        {
            return;
        }

        _liberado = true;
        _libres.Dispose();
    }
}

// La reserva de UN elevador. Dispose lo devuelve UNA sola vez aunque se llame varias (Interlocked: dos hilos
// liberando la misma reserva a la vez no deben devolver dos elevadores).
public sealed class ReservaElevador : IDisposable
{
    private ElevadoresTaller? _elevadores;

    internal ReservaElevador(ElevadoresTaller elevadores) => _elevadores = elevadores;

    public bool Activa => Volatile.Read(ref _elevadores) is not null;

    public void Dispose() => Interlocked.Exchange(ref _elevadores, null)?.Devolver();
}
