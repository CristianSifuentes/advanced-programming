namespace AutoShop.Store.Eventos;

// Avanzado 02 · Los DATOS de cada evento.
// Convención de .NET: un evento es EventHandler<TArgs>, es decir, void (object? sender, TArgs e).
//   sender → quién lo lanzó (la ColaTaller, el ServicioInspeccion...)
//   e      → qué pasó. Heredar de EventArgs es convención (desde .NET 4.5 no es obligatorio).
// Son inmutables: todos los suscriptores reciben el MISMO objeto y ninguno debe poder cambiárselo a los demás.
public sealed class VehiculoEnColaEventArgs(VehiculoMotorizado vehiculo, int posicion) : EventArgs
{
    public VehiculoMotorizado Vehiculo { get; } = vehiculo;

    public int Posicion { get; } = posicion;
}

public sealed class ColaLlenaEventArgs(VehiculoMotorizado rechazado, int plazas) : EventArgs
{
    public VehiculoMotorizado Rechazado { get; } = rechazado;

    public int Plazas { get; } = plazas;
}

public sealed class InspeccionCompletadaEventArgs(InformeInspeccion informe) : EventArgs
{
    public InformeInspeccion Informe { get; } = informe;
}
