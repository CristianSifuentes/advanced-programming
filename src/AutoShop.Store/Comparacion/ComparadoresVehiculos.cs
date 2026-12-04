namespace AutoShop.Store.Comparacion;

// ============================================================================
// Avanzado 16 · Comparar objetos. https://www.netmentor.es/entrada/comparar-objetos
//
// Un VehiculoMotorizado es una ENTIDAD: dos Seat León idénticos son dos coches distintos (por eso no se sobrescribe
// su Equals: la igualdad por defecto, por referencia, es la correcta). Pero a veces interesa otra noción de "igual"
// solo para una operación: "¿qué MODELOS hay en el taller?". Para eso no se toca la clase: se pasa un
// IEqualityComparer<T> a la operación (Distinct, GroupBy, HashSet, Dictionary...).
//
// Lo mismo con el orden: IComparer<T> para un orden concreto; IComparable<T> solo para el orden NATURAL del tipo
// (Matricula lo tiene: la antigüedad).
// ============================================================================
public static class ComparadoresVehiculos
{
    // Mismo fabricante y modelo, sin distinguir mayúsculas ("SEAT León" y "Seat león" son el mismo modelo).
    public static IEqualityComparer<VehiculoMotorizado> MismoModelo { get; } = new ComparadorMismoModelo();

    // Comparer<T>.Create a partir de una lambda: un orden sin escribir una clase para él.
    public static IComparer<VehiculoMotorizado> PorMarcaYModelo { get; } = Comparer<VehiculoMotorizado>.Create(static (a, b) =>
    {
        int porMarca = StringComparer.OrdinalIgnoreCase.Compare(a?.Marca, b?.Marca);
        return porMarca != 0 ? porMarca : StringComparer.OrdinalIgnoreCase.Compare(a?.Modelo, b?.Modelo);
    });

    private sealed class ComparadorMismoModelo : IEqualityComparer<VehiculoMotorizado>
    {
        public bool Equals(VehiculoMotorizado? x, VehiculoMotorizado? y) =>
            ReferenceEquals(x, y)
            || (x is not null && y is not null
                && string.Equals(x.Marca, y.Marca, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.Modelo, y.Modelo, StringComparison.OrdinalIgnoreCase));

        // Coherente con Equals: el hash también ignora mayúsculas (si no, "SEAT" y "Seat" caerían en cubos distintos
        // y HashSet ni siquiera llegaría a llamar a Equals).
        public int GetHashCode(VehiculoMotorizado obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Marca),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Modelo));
    }
}
