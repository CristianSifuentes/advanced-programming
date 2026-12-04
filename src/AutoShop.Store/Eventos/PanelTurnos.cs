namespace AutoShop.Store.Eventos;

// Avanzado 02 · Un SUSCRIPTOR: la pantalla de turnos de la sala de espera.
//
// Fuga de memoria clásica con eventos: al hacer cola.VehiculoLlegado += AlLlegar, la COLA guarda un delegado
// cuyo Target es ESTE panel. Mientras la cola viva, el panel no se puede recolectar aunque nadie más lo use.
// Por eso el panel se desuscribe en Dispose(): el que se suscribe es el responsable de desuscribirse.
// (El editor o publicador vive más que el suscriptor: ese es el caso peligroso.)
public sealed class PanelTurnos : IDisposable
{
    private readonly ColaTaller _cola;
    private readonly List<string> _pantalla = [];
    private bool _desuscrito;

    public PanelTurnos(ColaTaller cola)
    {
        _cola = cola ?? throw new ArgumentNullException(nameof(cola));
        _cola.VehiculoLlegado += AlLlegar;     // method group de instancia: Target = this
        _cola.VehiculoAtendido += AlAtender;
    }

    public IReadOnlyList<string> Pantalla => _pantalla.AsReadOnly();

    // Firma del manejador: (object? sender, TArgs e), la de EventHandler<TArgs>.
    private void AlLlegar(object? sender, VehiculoEnColaEventArgs e) =>
        _pantalla.Add($"Turno {e.Posicion}: {e.Vehiculo.Marca} {e.Vehiculo.Modelo}");

    private void AlAtender(object? sender, VehiculoEnColaEventArgs e) =>
        _pantalla.Add($"Pase a boxes: {e.Vehiculo.Marca} {e.Vehiculo.Modelo}");

    public void Dispose()
    {
        if (_desuscrito)
        {
            return;
        }

        _cola.VehiculoLlegado -= AlLlegar;
        _cola.VehiculoAtendido -= AlAtender;
        _desuscrito = true;
    }
}

// Otro suscriptor, del ServicioInspeccion: cuenta resultados sin que el servicio sepa que existe.
public sealed class EstadisticasInspeccion
{
    public int Favorables { get; private set; }

    public int Desfavorables { get; private set; }

    public void Escuchar(ServicioInspeccion servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);
        servicio.InspeccionCompletada += Contar;
    }

    public void DejarDeEscuchar(ServicioInspeccion servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);
        servicio.InspeccionCompletada -= Contar;
    }

    private void Contar(object? sender, InspeccionCompletadaEventArgs e)
    {
        if (e.Informe.Aprobado)
        {
            Favorables++;
        }
        else
        {
            Desfavorables++;
        }
    }
}
