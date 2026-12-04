using System.Globalization;
using System.Text;

namespace AutoShop.Store.Recursos;

// ============================================================================
// Avanzado 11 · El patrón Dispose completo, para una clase que se puede HEREDAR, síncrono y asíncrono.
//
// El diario del taller escribe anotaciones en un Stream (un fichero, en la práctica). Detrás de un FileStream hay
// un descriptor del sistema operativo: si no se libera, el fichero queda abierto (y bloqueado en Windows) hasta
// que el GC lo finalice... cuando le parezca. Además el StreamWriter guarda texto en un búfer: sin Dispose (o
// Flush) las últimas líneas NO llegan al fichero.
//
// Piezas del patrón:
//   Dispose()                 público, no virtual: Dispose(true) + GC.SuppressFinalize(this)
//   Dispose(bool disposing)   protected virtual: lo que sobrescriben las derivadas (llamando a base al final)
//   DisposeAsync()            público: DisposeAsyncCore() + Dispose(false) + GC.SuppressFinalize(this)
//   DisposeAsyncCore()        protected virtual: la parte asíncrona (vaciar el búfer sin bloquear el hilo)
//
// Matices respecto al artículo:
//   - Esta clase NO tiene finalizador (~DiarioTaller): solo usa recursos ADMINISTRADOS (el StreamWriter), que ya
//     tienen el suyo propio si lo necesitan. Un finalizador solo se escribe para un recurso NO administrado que la
//     clase posee directamente (un IntPtr), y hoy ni eso: se envuelve en un SafeHandle. Un finalizador innecesario
//     hace que cada objeto sobreviva a una recolección más y vaya a la cola de finalización.
//   - Aun así se llama a GC.SuppressFinalize: una DERIVADA podría añadir un finalizador (regla CA1816).
//   - Propiedad del recurso: quien lo crea lo libera. Si el Stream llega de fuera, 'dejarAbierto' dice si es nuestro
//     (como el parámetro leaveOpen de StreamWriter).
// ============================================================================
public class DiarioTaller : IDisposable, IAsyncDisposable
{
    private readonly TimeProvider _reloj;
    private StreamWriter? _escritor;   // null = liberado

    public DiarioTaller(Stream destino, bool dejarAbierto = false, TimeProvider? reloj = null)
    {
        ArgumentNullException.ThrowIfNull(destino);
        _escritor = new StreamWriter(destino, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), bufferSize: 4096, leaveOpen: dejarAbierto);
        _reloj = reloj ?? TimeProvider.System;
    }

    // Abre (o crea) el fichero en modo "añadir". Aquí el diario SÍ es el dueño del FileStream.
    public static DiarioTaller AbrirFichero(string ruta, TimeProvider? reloj = null) =>
        new(new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.Read, bufferSize: 1, useAsync: true), dejarAbierto: false, reloj);

    public int Anotaciones { get; private set; }

    // Avanzado 12 · Leer el diario línea a línea con yield: nunca hay más de una línea en memoria.
    // (Es lo que hace File.ReadLines; se escribe aquí para ver la relación entre yield y Dispose.)
    // El 'using' de dentro del iterador se convierte en un finally que se ejecuta al TERMINAR el recorrido... o al
    // LIBERAR el enumerador si quien recorre para antes (break, First, Take): foreach y LINQ llaman a Dispose.
    // Si alguien llama a GetEnumerator/MoveNext a mano y no libera el enumerador, el fichero queda abierto.
    public static IEnumerable<string> LeerAnotaciones(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        return Leer();

        IEnumerable<string> Leer()
        {
            using StreamReader lector = new(ruta);
            while (lector.ReadLine() is { } linea)
            {
                yield return linea;
            }
        }
    }

    public bool Liberado => _escritor is null;

    public void Anotar(string texto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(texto);
        Escritor.WriteLine(Linea(texto));
        Anotaciones++;
    }

    public async Task AnotarAsync(string texto, CancellationToken cancelacion = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(texto);
        await Escritor.WriteLineAsync(Linea(texto).AsMemory(), cancelacion);
        Anotaciones++;
    }

    // Usar un objeto liberado es un error de programación: ObjectDisposedException, nunca seguir en silencio.
    protected StreamWriter Escritor
    {
        get
        {
            ObjectDisposedException.ThrowIf(_escritor is null, this);
            return _escritor;
        }
    }

    private string Linea(string texto) =>
        string.Create(CultureInfo.InvariantCulture, $"{_reloj.GetUtcNow():yyyy-MM-dd HH:mm:ss} · {texto}");

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        Dispose(disposing: false);   // lo síncrono que quede (aquí nada administrado: ya lo hizo DisposeAsyncCore)
        GC.SuppressFinalize(this);
    }

    // disposing = true  → llamado desde Dispose(): se liberan los objetos administrados.
    // disposing = false → llamado desde un finalizador (o desde DisposeAsync tras liberarlos): NO se tocan otros
    //                     objetos, que pueden haber sido finalizados ya. Solo recursos no administrados propios.
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _escritor?.Dispose();   // vacía el búfer y cierra el Stream si es nuestro
        }

        _escritor = null;
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_escritor is not null)
        {
            await _escritor.DisposeAsync().ConfigureAwait(false);
        }

        _escritor = null;
    }
}

// Una DERIVADA que necesita hacer algo al liberarse: escribir el cierre de la jornada ANTES de que la base cierre
// el fichero. Por eso cada override hace lo suyo primero y llama a base al final.
public sealed class DiarioJornada(Stream destino, bool dejarAbierto = false, TimeProvider? reloj = null)
    : DiarioTaller(destino, dejarAbierto, reloj)
{
    private bool _cerrada;

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_cerrada && !Liberado)
        {
            Anotar($"Fin de jornada: {Anotaciones} anotaciones");
        }

        _cerrada = true;
        base.Dispose(disposing);
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        if (!_cerrada && !Liberado)
        {
            await AnotarAsync($"Fin de jornada: {Anotaciones} anotaciones").ConfigureAwait(false);
        }

        _cerrada = true;
        await base.DisposeAsyncCore().ConfigureAwait(false);
    }
}
