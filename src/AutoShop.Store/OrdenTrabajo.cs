using AutoShop.Store.Presupuestos;

namespace AutoShop.Store;

public sealed record TareaTaller(string Descripcion, decimal Horas);

// Lección 26 · Dos PILAS (Stack<T>, LIFO) para deshacer y rehacer, como en cualquier editor.
//
// Cada cambio de la orden se apila en _deshacer. Deshacer = sacar el ÚLTIMO cambio (Pop) y aplicar
// su contrario; ese cambio pasa a _rehacer. Siempre se deshace lo más reciente primero: eso es LIFO.
//
//   Agregar(Frenos)  Agregar(Aceite)  Quitar(Frenos)      _deshacer (cima arriba)   _rehacer
//                                                          Quitar Frenos             (vacía)
//                                                          Agregar Aceite
//                                                          Agregar Frenos
//   Deshacer() → saca "Quitar Frenos", vuelve a poner Frenos en su sitio, lo apila en _rehacer.
//   Un cambio NUEVO vacía _rehacer: la "rama" de lo deshecho ya no tiene sentido.
//
// Lección 35 · Constructor primario. El parámetro 'vehiculo' solo inicializa la propiedad Vehiculo
// (no se captura): la propiedad es de solo lectura y valida en su inicializador.
public sealed class OrdenTrabajo(VehiculoMotorizado vehiculo)
{
    private readonly List<TareaTaller> _tareas = [];
    private readonly Stack<Cambio> _deshacer = new();
    private readonly Stack<Cambio> _rehacer = new();

    public VehiculoMotorizado Vehiculo { get; } = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));

    public IReadOnlyList<TareaTaller> Tareas => _tareas.AsReadOnly();

    public decimal HorasTotales => _tareas.Sum(t => t.Horas);

    // Avanzado 08 · La orden es MUTABLE a propósito (se edita, se deshace...). Lo que se entrega al cliente es una
    // FOTO inmutable de ella: después de Presupuestar(), deshacer o añadir tareas no cambia el presupuesto dado.
    // Ojo con Tareas: es una VISTA (AsReadOnly) de la lista interna. Quien la guarde verá los cambios futuros.
    public Presupuesto Presupuestar()
    {
        decimal precioHora = TarifasTaller.PrecioHora.GetValueOrDefault(Vehiculo.Tipo, 60m);
        return new Presupuesto
        {
            Vehiculo = $"{Vehiculo.Marca} {Vehiculo.Modelo}",
            Lineas = [.. _tareas.Select(t => new LineaPresupuesto(t.Descripcion, t.Horas * precioHora))],
        };
    }

    public bool PuedeDeshacer => _deshacer.Count > 0;

    public bool PuedeRehacer => _rehacer.Count > 0;

    // Peek: qué se desharía, sin deshacerlo.
    public string? SiguienteADeshacer => _deshacer.TryPeek(out Cambio cambio) ? cambio.ToString() : null;

    // La pila entera, de la cima (lo más reciente) al fondo: así recorre un foreach a un Stack<T>.
    public IEnumerable<string> Historial => _deshacer.Select(c => c.ToString());

    public void Agregar(TareaTaller tarea)
    {
        ArgumentNullException.ThrowIfNull(tarea);
        Hacer(new Cambio(EsAlta: true, tarea, _tareas.Count));
    }

    public bool Quitar(string descripcion)
    {
        int posicion = _tareas.FindIndex(t => t.Descripcion.Equals(descripcion, StringComparison.OrdinalIgnoreCase));
        if (posicion < 0)
        {
            return false;
        }

        Hacer(new Cambio(EsAlta: false, _tareas[posicion], posicion));
        return true;
    }

    public bool Deshacer()
    {
        if (!_deshacer.TryPop(out Cambio cambio))   // TryPop: sin excepción si la pila está vacía
        {
            return false;
        }

        Aplicar(cambio.Contrario());
        _rehacer.Push(cambio);
        return true;
    }

    public bool Rehacer()
    {
        if (!_rehacer.TryPop(out Cambio cambio))
        {
            return false;
        }

        Aplicar(cambio);
        _deshacer.Push(cambio);
        return true;
    }

    private void Hacer(Cambio cambio)
    {
        Aplicar(cambio);
        _deshacer.Push(cambio);
        _rehacer.Clear();
    }

    // Se guarda la POSICIÓN para que deshacer un "Quitar" devuelva la tarea a su sitio, no al final.
    private void Aplicar(Cambio cambio)
    {
        if (cambio.EsAlta)
        {
            _tareas.Insert(cambio.Posicion, cambio.Tarea);
        }
        else
        {
            _tareas.RemoveAt(cambio.Posicion);
        }
    }

    // Un cambio guarda lo necesario para aplicarse y para invertirse (patrón Command, simplificado).
    // Es un struct pequeño (lección 23): se copia al apilar, y la pila guarda los valores en su array.
    private readonly record struct Cambio(bool EsAlta, TareaTaller Tarea, int Posicion)
    {
        public Cambio Contrario() => this with { EsAlta = !EsAlta };

        public override string ToString() => $"{(EsAlta ? "Agregar" : "Quitar")} {Tarea.Descripcion}";
    }
}
