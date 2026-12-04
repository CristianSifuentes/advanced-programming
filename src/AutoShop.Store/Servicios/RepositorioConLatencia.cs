namespace AutoShop.Store;

// Avanzado 07 · DECORADOR que simula la red: envuelve otro repositorio y añade una espera antes de cada operación.
// Sirve para ver en la demostración y en los tests lo que pasa con una base de datos real (lección 6) sin tenerla.
//
// Task.Delay NO bloquea ningún hilo: programa un temporizador y devuelve un Task que se completa al vencer.
// Thread.Sleep sí lo bloquearía (lección 19: así se agota el thread pool).
// Cuenta cuántas operaciones hay en curso a la vez, para comprobar el límite de InspeccionarVariasAsync.
public sealed class RepositorioConLatencia(IRepositorioVehiculos interno, TimeSpan latencia) : IRepositorioVehiculos
{
    private readonly IRepositorioVehiculos _interno = interno ?? throw new ArgumentNullException(nameof(interno));
    private int _enCurso;
    private int _maximoEnCurso;

    public TimeSpan Latencia { get; } = latencia;

    public int MaximoEnCurso => Volatile.Read(ref _maximoEnCurso);

    public async Task<VehiculoMotorizado?> BuscarAsync(string matricula, CancellationToken cancelacion = default)
    {
        await EsperarAsync(cancelacion);
        return await _interno.BuscarAsync(matricula, cancelacion);
    }

    public async Task GuardarInspeccionAsync(string matricula, bool aprobado, DateTimeOffset fecha, CancellationToken cancelacion = default)
    {
        await EsperarAsync(cancelacion);
        await _interno.GuardarInspeccionAsync(matricula, aprobado, fecha, cancelacion);
    }

    private async Task EsperarAsync(CancellationToken cancelacion)
    {
        // Interlocked: varias continuaciones pueden ejecutarse a la vez en hilos distintos del pool.
        int ahora = Interlocked.Increment(ref _enCurso);
        int maximo;
        do
        {
            maximo = Volatile.Read(ref _maximoEnCurso);
        }
        while (ahora > maximo && Interlocked.CompareExchange(ref _maximoEnCurso, ahora, maximo) != maximo);

        try
        {
            await Task.Delay(Latencia, cancelacion);   // si se cancela, lanza TaskCanceledException
        }
        finally
        {
            Interlocked.Decrement(ref _enCurso);
        }
    }
}
