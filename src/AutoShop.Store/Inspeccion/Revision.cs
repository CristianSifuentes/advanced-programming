namespace AutoShop.Store.Inspeccion;

// ============================================================================
// Avanzado 04 · CONTRAVARIANZA ('in'). https://www.netmentor.es/entrada/covariance-contravariance-csharp
//
// IGarajeLectura<out T> (curso intermedio) es COVARIANTE: T solo SALE. Un garaje de motos se lee como
// garaje de vehículos porque todo lo que sale de él es un vehículo.
//
// IRevision<in T> es lo contrario: T solo ENTRA (es parámetro, nunca retorno). Una revisión que sabe revisar
// CUALQUIER VehiculoMotorizado sabe revisar una Moto, así que:
//     IRevision<VehiculoMotorizado>  →  se puede usar como  →  IRevision<Moto>
// La flecha va "al revés" que la herencia (Moto → VehiculoMotorizado): por eso se llama CONTRA-varianza.
//
// Regla para recordarlo: 'out' = el tipo sale (retornos) · 'in' = el tipo entra (parámetros).
// El compilador lo comprueba: con 'in T', un método que DEVUELVA T no compila (CS1961).
// ============================================================================
public interface IRevision<in TVehiculo>
    where TVehiculo : VehiculoMotorizado
{
    string Nombre { get; }

    IReadOnlyList<string> Revisar(TVehiculo vehiculo);
}

// Sirve para todos: aplica las reglas del Inspector (lección 1).
public sealed class RevisionGeneral(Inspector inspector) : IRevision<VehiculoMotorizado>
{
    private readonly Inspector _inspector = inspector ?? throw new ArgumentNullException(nameof(inspector));

    public string Nombre => "Revisión general";

    public IReadOnlyList<string> Revisar(VehiculoMotorizado vehiculo) => _inspector.Revisar(vehiculo);
}

// Solo para motos: necesita miembros que únicamente tiene Moto.
public sealed class RevisionMoto : IRevision<Moto>
{
    public string Nombre => "Revisión de moto";

    public IReadOnlyList<string> Revisar(Moto vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        List<string> defectos = [];
        if (vehiculo.NumeroRuedas != 2)
        {
            defectos.Add($"Una moto con {vehiculo.NumeroRuedas} ruedas necesita homologación especial");
        }
        if (vehiculo.FueEvaluada && !vehiculo.EstaAprobado)
        {
            defectos.Add($"Evaluación previa suspendida: {vehiculo.Observaciones}");
        }
        return defectos;
    }
}

// Avanzado 04 · IComparer<in T> también es contravariante: un comparador de VehiculoMotorizado ordena
// una List<Moto> (List<Moto>.Sort pide un IComparer<Moto>).
public sealed class ComparadorPorPotencia : IComparer<VehiculoMotorizado>
{
    public static readonly ComparadorPorPotencia Instancia = new();

    public int Compare(VehiculoMotorizado? x, VehiculoMotorizado? y) =>
        (x, y) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            _ => x.PotenciaMotor.CompareTo(y.PotenciaMotor),
        };
}
