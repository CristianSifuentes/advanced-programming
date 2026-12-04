using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store;

// Menor valor = más urgente (PriorityQueue saca primero la prioridad MÁS BAJA).
public enum Urgencia
{
    Critica = 0,   // no frena, no arranca en la carretera...
    Alta = 1,
    Normal = 2,
    Baja = 3,
}

// Lección 29 · PriorityQueue<TElement, TPriority>: no sale el primero que llegó, sino el más urgente.
//
// La cola del taller (ColaTaller, lección 25) es justa pero ciega: una grúa con un coche sin frenos
// espera detrás de un cambio de aceite. El triaje atiende por urgencia.
//
// Detalle importante: con la MISMA prioridad, PriorityQueue NO garantiza ningún orden (ni el de llegada
// ni el inverso: es un montículo, lo que el artículo no explica). Para que dentro de cada urgencia se
// respete el orden de llegada, la prioridad es una TUPLA (Urgencia, Turno): se compara primero la
// urgencia y, si empatan, el turno (lección 21: ValueTuple compara elemento a elemento).
public sealed class TriajeTaller
{
    private readonly PriorityQueue<VehiculoMotorizado, (Urgencia Urgencia, long Turno)> _pendientes = new();
    private long _siguienteTurno;

    public int Pendientes => _pendientes.Count;

    public long Registrar(VehiculoMotorizado vehiculo, Urgencia urgencia)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        if (!Enum.IsDefined(urgencia))
        {
            throw new ArgumentOutOfRangeException(nameof(urgencia), urgencia, "Urgencia desconocida.");
        }

        long turno = _siguienteTurno++;
        _pendientes.Enqueue(vehiculo, (urgencia, turno));   // O(log n)
        return turno;
    }

    public bool TryAtender([NotNullWhen(true)] out VehiculoMotorizado? vehiculo, out Urgencia urgencia)
    {
        bool hay = _pendientes.TryDequeue(out vehiculo, out (Urgencia Urgencia, long Turno) prioridad);   // O(log n)
        urgencia = prioridad.Urgencia;
        return hay;
    }

    public bool TryVerSiguiente([NotNullWhen(true)] out VehiculoMotorizado? vehiculo) =>
        _pendientes.TryPeek(out vehiculo, out _);   // O(1): el más urgente está siempre en la raíz

    // Una PriorityQueue no permite CAMBIAR la prioridad de un elemento. Hasta .NET 8 había que
    // reconstruir la cola; desde .NET 9 existe Remove (O(n): busca recorriendo) y se vuelve a encolar.
    // Se conserva el turno original: empeorar o mejorar la urgencia no hace perder la antigüedad.
    public bool Reclasificar(VehiculoMotorizado vehiculo, Urgencia nueva)
    {
        if (!_pendientes.Remove(vehiculo, out VehiculoMotorizado? quitado, out (Urgencia Urgencia, long Turno) anterior))
        {
            return false;
        }

        _pendientes.Enqueue(quitado, (nueva, anterior.Turno));
        return true;
    }

    // UnorderedItems: lo que hay DENTRO, en el orden del array del montículo (que no es el de salida).
    // Para enseñarlo en orden de atención hay que ordenar una copia.
    public IReadOnlyList<(VehiculoMotorizado Vehiculo, Urgencia Urgencia, long Turno)> VerEnOrden() =>
        [.. _pendientes.UnorderedItems
            .OrderBy(x => x.Priority)
            .Select(x => (x.Element, x.Priority.Urgencia, x.Priority.Turno))];
}
