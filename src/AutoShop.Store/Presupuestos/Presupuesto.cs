using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AutoShop.Store.Textos;

namespace AutoShop.Store.Presupuestos;

// ============================================================================
// Avanzado 08 · Inmutabilidad. https://www.netmentor.es/entrada/inmutabilidad-csharp
//
// Un presupuesto es una FOTO de la orden de trabajo en un momento: se envía al cliente, se guarda, se compara con
// la factura. Si alguien pudiera cambiarlo después, el cliente habría aceptado un precio que ya no existe.
// Por eso es INMUTABLE: una vez creado no cambia; "cambiarlo" es crear otro.
//
//   record + init        las propiedades solo se asignan al crear (o en un 'with')
//   'with'               copia el objeto cambiando algunas propiedades: el original queda intacto
//   ImmutableList<T>     Add/Remove devuelven una lista NUEVA (que comparte la mayor parte de su estructura)
//   FrozenDictionary     diccionario que no cambia y está optimizado para leer (se paga al crearlo)
//
// Ventajas: se puede compartir entre hilos sin candados (lección 7), no hay que copiarlo "por si acaso" y no
// cambia por sorpresa. Coste: cada cambio crea objetos nuevos (en un bucle muy caliente, puede notarse).
// ============================================================================
public sealed record LineaPresupuesto(string Concepto, decimal Importe);

public sealed record Presupuesto
{
    public required string Vehiculo { get; init; }

    // ImmutableList y no IReadOnlyList<T>: una "vista de solo lectura" de una List (AsReadOnly) no impide que el
    // DUEÑO de la lista la cambie, y quien tiene la vista ve el cambio. Una ImmutableList no la cambia nadie.
    public ImmutableList<LineaPresupuesto> Lineas { get; init; } = [];

    // La validación va en el accesor init: se ejecuta al crear Y en cada 'with'. Un presupuesto con un
    // descuento del 150 % no puede existir, ni siquiera como copia de otro.
    public decimal Descuento
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 0.5m);   // la política del taller: máximo 50 %
            field = value;
        }
    }

    public decimal Subtotal => Lineas.Sum(static l => l.Importe);

    public decimal Total => Math.Round(Subtotal * (1 - Descuento), 2);

    // Avanzado 14 · La línea del total para el cliente, en su idioma y siempre en euros.
    public string Resumen(CultureInfo idioma) =>
        TextosTaller.Formatear(nameof(Mensajes.PresupuestoTotal), idioma, Vehiculo, TextosTaller.Euros(Total, idioma));

    // "Métodos que modifican" en un tipo inmutable: devuelven OTRO presupuesto (como string.Replace o DateTime.AddDays).
    public Presupuesto ConLinea(string concepto, decimal importe)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(concepto);
        ArgumentOutOfRangeException.ThrowIfNegative(importe);
        return this with { Lineas = Lineas.Add(new LineaPresupuesto(concepto, importe)) };
    }

    public Presupuesto ConDescuento(decimal descuento) => this with { Descuento = descuento };

    public Presupuesto SinLinea(string concepto) =>
        this with { Lineas = Lineas.RemoveAll(l => l.Concepto.Equals(concepto, StringComparison.OrdinalIgnoreCase)) };
}

// Tarifas por hora del taller: se leen en cada presupuesto y no cambian mientras la aplicación vive.
// FrozenDictionary (.NET 8): al crearse analiza las claves y elige la estructura más rápida para BUSCAR.
public static class TarifasTaller
{
    public static FrozenDictionary<string, decimal> PrecioHora { get; } = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
    {
        ["Coche"] = 55m,
        ["Moto"] = 45m,
        ["Camión"] = 80m,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
}
