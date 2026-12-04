namespace AutoShop.Store.Inspeccion;

// ============================================================================
// Avanzado 01 · Delegados. https://www.netmentor.es/entrada/delegados-csharp
//
// Un DELEGADO es un tipo cuyos valores son "referencias a métodos" con una firma concreta.
// Esta línea declara un TIPO nuevo (como una clase): ReglaInspeccion. Cualquier método que reciba un
// VehiculoMotorizado y devuelva string? encaja en él, se llame como se llame y esté donde esté.
//
// Hasta ahora, en ServicioInspeccion los defectos llegaban ya escritos desde fuera (una lista de strings).
// Con reglas como delegados el taller DESCUBRE los defectos: cada regla mira el vehículo y devuelve
// la descripción del defecto o null si todo está bien. Añadir una regla nueva no toca ninguna clase.
//
// Por dentro, el compilador genera una clase sellada que hereda de System.MulticastDelegate con
// un método Invoke(VehiculoMotorizado) : string?. Llamar a regla(v) es llamar a regla.Invoke(v).
// ============================================================================
public delegate string? ReglaInspeccion(VehiculoMotorizado vehiculo);

// Reglas del taller: métodos ESTÁTICOS normales. Ninguno sabe que acabará dentro de un delegado.
// Avanzado 03 · Las lambdas de dentro no capturan nada, así que el compilador guarda UNA instancia del delegado
// en caché y la reutiliza en cada llamada (sin reservar memoria). 'static' lo GARANTIZA: si alguien añade una
// captura (por ejemplo, un umbral de desgaste en una variable), deja de compilar (CS8820).
public static class ReglasInspeccion
{
    public static string? NeumaticosGastados(VehiculoMotorizado vehiculo) =>
        vehiculo is Coche coche && coche.Neumaticos.Any(static n => n.NecesitaCambio)
            ? "Neumáticos con desgaste igual o superior al 80 %"
            : null;

    public static string? PresionBaja(VehiculoMotorizado vehiculo) =>
        vehiculo is Coche coche && coche.Neumaticos.Any(static n => n.PresionBaja)
            ? "Presión de neumáticos por debajo de la recomendada"
            : null;

    public static string? CamionAlLimite(VehiculoMotorizado vehiculo) =>
        vehiculo is Camion camion && camion.CargaActual > camion.CapacidadCarga * 0.9m
            ? $"Carga al {camion.CargaActual / camion.CapacidadCarga:P0} de la capacidad"
            : null;

    // Las reglas habituales, en el orden en que las revisa el taller.
    public static IReadOnlyList<ReglaInspeccion> Basicas { get; } = [NeumaticosGastados, PresionBaja, CamionAlLimite];
}

// Una regla con ESTADO: el límite cambia según la vía (ciudad, autovía...). Aquí el delegado apunta a un
// método de INSTANCIA, y guarda además el objeto (Delegate.Target) sobre el que se llamará.
public sealed class LimiteVelocidad(decimal maximaPermitida)
{
    public decimal MaximaPermitida { get; } = Validar.MayorQueCero(maximaPermitida, nameof(maximaPermitida));

    public string? Revisar(VehiculoMotorizado vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        return vehiculo.VelocidadActual > MaximaPermitida
            ? $"Circulaba a {vehiculo.VelocidadActual} km/h con límite {MaximaPermitida}"
            : null;
    }
}
