namespace AutoShop.Store;

public interface IEvaluable
{
    bool EstaAprobado { get; }
    // DateTime? = Nullable<DateTime>: null significa "todavía no se ha evaluado".
    // Con DateTime a secas, el valor por defecto sería 01/01/0001: una fecha falsa que parece real.
    DateTime? FechaEvaluacion { get; }
    string Observaciones { get; }

    void Evaluar(bool aprobado, string observaciones);
}
