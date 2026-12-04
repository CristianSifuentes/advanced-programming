using AutoShop.Store;

namespace AutoShop.Api;

// Avanzado 15 · El taller dentro de un servidor web: UNA instancia (singleton) compartida por todas las peticiones,
// que llegan a la vez desde hilos distintos.
//
// ColaTaller y RepositorioVehiculosEnMemoria se escribieron para un solo hilo (Queue, Dictionary y List no son
// seguros si dos peticiones escriben a la vez). En vez de cambiar el dominio, el acceso se SERIALIZA aquí con un
// SemaphoreSlim(1): como un lock, pero que se puede esperar con await sin bloquear el hilo (lock no admite await
// dentro). Con el repositorio de MySQL la base de datos ya resuelve la concurrencia; la cola seguiría necesitándolo.
public sealed class TallerEnVivo(ColaTaller cola, RepositorioVehiculosEnMemoria repositorio, ServicioInspeccion servicio) : IDisposable
{
    private readonly SemaphoreSlim _turno = new(1, 1);

    public ColaTaller Cola { get; } = cola;

    public async Task<T> EnExclusivaAsync<T>(Func<RepositorioVehiculosEnMemoria, ColaTaller, ServicioInspeccion, Task<T>> operacion, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(operacion);
        await _turno.WaitAsync(cancelacion);
        try
        {
            return await operacion(repositorio, Cola, servicio);
        }
        finally
        {
            _turno.Release();
        }
    }

    public Task<T> EnExclusivaAsync<T>(Func<RepositorioVehiculosEnMemoria, ColaTaller, T> operacion, CancellationToken cancelacion) =>
        EnExclusivaAsync((r, c, _) => Task.FromResult(operacion(r, c)), cancelacion);

    public void Dispose() => _turno.Dispose();
}
