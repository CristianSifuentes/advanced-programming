using System.Runtime.CompilerServices;

namespace AutoShop.Store;

// Implementación REAL (sencilla) del repositorio, para la aplicación de consola.
// En la lección 30 (stub, fake, mock) se verá que esto, usado en un test, es un "fake":
// una implementación de verdad, pero simplificada (memoria en vez de base de datos).
public sealed class RepositorioVehiculosEnMemoria : IRepositorioVehiculos
{
    // Lección 28 · La CLAVE es una Matricula (readonly record struct, lección 22), no un string.
    // Antes era Dictionary<string, ...> con StringComparer.OrdinalIgnoreCase: Registrar normalizaba,
    // pero Buscar("1234bcd") no, y no encontraba el "1234 BCD" guardado (el comparador ignora
    // mayúsculas, no espacios ni guiones). Con Matricula como clave, la normalización la hace el
    // TIPO al construirse, y Equals/GetHashCode por valor (generados por 'record') hacen el resto.
    private readonly Dictionary<Matricula, VehiculoMotorizado> _vehiculos = [];
    private readonly List<string> _historial = [];

    public IReadOnlyList<string> Historial => _historial.AsReadOnly();

    public int Count => _vehiculos.Count;

    // Indexador de escritura: añade si no existe y SUSTITUYE si ya existía (no lanza).
    public void Registrar(string matricula, VehiculoMotorizado vehiculo) =>
        _vehiculos[Matricula.TryParse(matricula, null, out Matricula clave)
            ? clave
            : throw new ArgumentException("Matrícula inválida.", nameof(matricula))] = vehiculo;

    // Una sola búsqueda en el diccionario. Una matrícula inválida no puede estar: null sin buscar.
    public VehiculoMotorizado? Buscar(string matricula) =>
        Matricula.TryParse(matricula, null, out Matricula clave) ? _vehiculos.GetValueOrDefault(clave) : null;

    public void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha) =>
        _historial.Add($"{fecha:yyyy-MM-dd} {matricula}: {(aprobado ? "favorable" : "desfavorable")}");

    // Avanzado 07 · En memoria no hay nada que esperar: el resultado ya está. No se escribe 'async' (crearía una
    // máquina de estados para nada) ni Task.Run (gastaría un hilo del pool para un trabajo instantáneo):
    // se devuelve un Task YA COMPLETADO con Task.FromResult / Task.CompletedTask.
    // La cancelación se respeta igualmente: si ya está pedida, se devuelve un Task cancelado.
    public Task<VehiculoMotorizado?> BuscarAsync(string matricula, CancellationToken cancelacion = default) =>
        cancelacion.IsCancellationRequested
            ? Task.FromCanceled<VehiculoMotorizado?>(cancelacion)
            : Task.FromResult(Buscar(matricula));

    public Task GuardarInspeccionAsync(string matricula, bool aprobado, DateTimeOffset fecha, CancellationToken cancelacion = default)
    {
        if (cancelacion.IsCancellationRequested)
        {
            return Task.FromCanceled(cancelacion);
        }

        GuardarInspeccion(matricula, aprobado, fecha);
        return Task.CompletedTask;
    }

    // Avanzado 12 · Las matrículas como secuencia ASÍNCRONA, con la misma forma que la de MySQL. Se recorre una COPIA
    // de las claves: si alguien registra un vehículo mientras se recorre, el diccionario no lanza "colección
    // modificada". No hay ningún await (en memoria no hay nada que esperar), pero la forma es la misma que la de
    // MySQL. [EnumeratorCancellation] hace que el token de WithCancellation(...) llegue aquí.
    public async IAsyncEnumerable<string> MatriculasAsync([EnumeratorCancellation] CancellationToken cancelacion = default)
    {
        Matricula[] copia = [.. _vehiculos.Keys.OrderBy(m => m.Valor, StringComparer.Ordinal)];
        foreach (Matricula matricula in copia)
        {
            cancelacion.ThrowIfCancellationRequested();
            yield return matricula;
        }
    }
}
