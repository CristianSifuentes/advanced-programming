using System.Collections.Concurrent;

namespace AutoShop.Store.Campanas;

// ============================================================================
// Avanzado 22 · ValueTask. https://www.netmentor.es/entrada/explicacion-valuetask
//
// Las campañas de un modelo cambian pocas veces al día, y el taller pregunta por los mismos modelos una y otra
// vez. Este decorador guarda la respuesta del catálogo un tiempo (TTL) y, mientras vale, responde SIN esperar:
//
//   acierto (casi siempre)  → new ValueTask<T>(resultado)   un struct en la pila: CERO objetos nuevos
//   petición ya en marcha   → new ValueTask<T>(tarea)       envuelve el Task que ya existe: cero objetos nuevos
//   fallo de caché          → la llamada HTTP de verdad     ahí sí hay un Task (y una conexión, y un JSON...)
//
// Con Task<T> en la interfaz, el acierto necesitaría Task.FromResult(...): un objeto en el heap por llamada (un
// Task<T> con un resultado concreto no se puede reutilizar entre llamadas... salvo que se guarde, ver abajo).
//
// Detalles que importan:
//   - Se guarda una PROMESA (TaskCompletionSource), no la lista: si cien peticiones del mismo modelo llegan a la
//     vez sin nada en caché, una llama al servicio y las demás esperan esa misma respuesta (contra la "estampida").
//   - Los errores NO se guardan: un fallo del servicio externo se reintenta en la siguiente llamada.
//   - El origen se pide con una fábrica en cada fallo: el cliente HTTP tipado es transitorio (lección 13) y no
//     debe quedarse capturado dentro de un singleton.
//   - TimeProvider (lección 7): los tests adelantan el reloj en vez de esperar al TTL.
// ============================================================================
public sealed class CatalogoCampanasEnCache(Func<ICatalogoCampanas> origen, TimeProvider reloj, TimeSpan duracion) : ICatalogoCampanas
{
    private readonly Func<ICatalogoCampanas> _origen = origen ?? throw new ArgumentNullException(nameof(origen));
    private readonly TimeProvider _reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
    private readonly ConcurrentDictionary<(string Marca, string Modelo), Entrada> _entradas = new(ComparadorClave.Instancia);

    public TimeSpan Duracion { get; } = duracion > TimeSpan.Zero ? duracion : throw new ArgumentOutOfRangeException(nameof(duracion));

    private sealed record Entrada(Task<IReadOnlyList<CampanaRevision>> Tarea, DateTimeOffset Caduca);

    public ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marca);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelo);
        (string, string) clave = (marca, modelo);

        while (true)
        {
            _entradas.TryGetValue(clave, out Entrada? entrada);
            if (entrada is not null && entrada.Caduca > _reloj.GetUtcNow() && !entrada.Tarea.IsFaulted && !entrada.Tarea.IsCanceled)
            {
                // Camino rápido: el resultado ya está → va DENTRO del ValueTask, sin crear nada en el heap.
                return entrada.Tarea.IsCompletedSuccessfully
                    ? new ValueTask<IReadOnlyList<CampanaRevision>>(entrada.Tarea.Result)
                    : Esperar(entrada.Tarea, cancelacion);
            }

            // Fallo de caché: se intenta PUBLICAR una promesa antes de llamar al origen. Si otra petición ganó la
            // carrera, se vuelve arriba y se usa la suya: una sola llamada HTTP por modelo, aunque lleguen cien a la vez.
            TaskCompletionSource<IReadOnlyList<CampanaRevision>> promesa = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Entrada nueva = new(promesa.Task, _reloj.GetUtcNow() + Duracion);
            bool publicada = entrada is null ? _entradas.TryAdd(clave, nueva) : _entradas.TryUpdate(clave, nueva, entrada);
            if (publicada)
            {
                _ = CompletarAsync(promesa, marca, modelo);
                return Esperar(promesa.Task, cancelacion);
            }
        }
    }

    // Quien espera una consulta compartida sí puede dejar de esperarla (WaitAsync) sin cancelarla para los demás.
    private static ValueTask<IReadOnlyList<CampanaRevision>> Esperar(Task<IReadOnlyList<CampanaRevision>> tarea, CancellationToken cancelacion) =>
        new(cancelacion.CanBeCanceled ? tarea.WaitAsync(cancelacion) : tarea);

    // La consulta al origen no lleva el CancellationToken de quien llama: la comparten todos los que lleguen
    // mientras tanto, y que el primero cancele no debe cancelársela a los demás. Las excepciones no se escapan
    // (no hay nadie esperando este método): van a la promesa, y una entrada con error se ignora en la siguiente
    // llamada, así que los errores no se quedan en caché.
    private async Task CompletarAsync(TaskCompletionSource<IReadOnlyList<CampanaRevision>> promesa, string marca, string modelo)
    {
        try
        {
            promesa.SetResult(await _origen().BuscarAsync(marca, modelo, CancellationToken.None).ConfigureAwait(false));
        }
        catch (Exception ex)
        {
            promesa.SetException(ex);
        }
    }

    // "Seat"/"León" y "seat"/"león" son el mismo modelo.
    private sealed class ComparadorClave : IEqualityComparer<(string Marca, string Modelo)>
    {
        public static readonly ComparadorClave Instancia = new();

        public bool Equals((string Marca, string Modelo) x, (string Marca, string Modelo) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Marca, y.Marca) && StringComparer.OrdinalIgnoreCase.Equals(x.Modelo, y.Modelo);

        public int GetHashCode((string Marca, string Modelo) clave) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(clave.Marca), StringComparer.OrdinalIgnoreCase.GetHashCode(clave.Modelo));
    }
}
