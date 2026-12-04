namespace AutoShop.Store;

// Clase para estudiar los SEIS modificadores de acceso, uno por miembro.
// Las dos preguntas que deciden quién ve un miembro:
//   1. ¿Desde qué ENSAMBLADO? (AutoShop.Store, o de fuera: AutoShop.App)
//   2. ¿Desde una clase DERIVADA o desde otra cualquiera?
//
//                         misma clase  derivada en Store  otra clase en Store  derivada en App  otra clase en App
//   public                     ✅            ✅                  ✅                  ✅                ✅
//   protected internal         ✅            ✅                  ✅                  ✅                ❌
//   internal                   ✅            ✅                  ✅                  ❌                ❌
//   protected                  ✅            ✅                  ❌                  ✅                ❌
//   private protected          ✅            ✅                  ❌                  ❌                ❌
//   private                    ✅            ❌                  ❌                  ❌                ❌
//
// Truco para recordar las dos combinadas:
//   protected internal = protected O internal  (suma: basta con cumplir una)
//   private protected  = protected Y internal  (intersección: hay que cumplir las dos)
//
// Comprobado con ConcesionarioOficial (derivada en Store), Taller (otra clase en Store)
// y Franquicia (derivada en App, en Lecciones/Leccion03Encapsulamiento.cs).
public class Concesionario
{
    // public: el contrato que ve todo el mundo.
    public string Nombre { get; }

    // private: solo esta clase. Ni las derivadas lo ven.
    private readonly decimal _margenBeneficio;

    // internal: cualquier código de AutoShop.Store (y de AutoShop.Tests por InternalsVisibleTo).
    // Un detalle de implementación del ensamblado, no algo que deba usar la App.
    internal string CodigoInterno => $"CON-{Nombre.ToUpperInvariant()}";

    // protected: esta clase y sus derivadas, estén en el ensamblado que estén.
    protected decimal Comision(decimal precio) => Math.Round(precio * 0.03m, 2);

    // protected internal: derivadas (de cualquier ensamblado) O cualquier clase de Store.
    protected internal decimal DescuentoMaximo => 0.10m;

    // private protected: derivadas, pero SOLO las de este ensamblado.
    // Útil cuando quieres dejar un "gancho" a tus propias subclases sin abrirlo a herencias de fuera.
    private protected decimal AplicarRebajaFabrica(decimal precio) => precio * 0.95m;

    public Concesionario(string nombre, decimal margenBeneficio)
    {
        Nombre = nombre;
        _margenBeneficio = margenBeneficio;
    }

    // El dato privado se usa por dentro; fuera solo se ve el resultado.
    public decimal PrecioVenta(decimal coste) => Math.Round(coste * (1 + _margenBeneficio), 2);

    // Un método public puede apoyarse en una clase internal: el detalle queda dentro de Store.
    public string Ficha() => Taller.Etiqueta(this);
}

// Derivada en el MISMO ensamblado: ve todo salvo lo private.
public sealed class ConcesionarioOficial : Concesionario
{
    public ConcesionarioOficial(string nombre) : base(nombre, 0.12m)
    {
    }

    public decimal PrecioPromocion(decimal coste)
    {
        decimal precio = AplicarRebajaFabrica(PrecioVenta(coste));   // private protected ✅ (derivada + Store)
        precio -= Comision(precio);                                  // protected ✅
        _ = CodigoInterno;                                           // internal ✅
        // _ = _margenBeneficio;                                     // ❌ CS0122: private de Concesionario
        return Math.Round(precio * (1 - DescuentoMaximo), 2);        // protected internal ✅
    }
}

// Otra clase del mismo ensamblado, sin herencia: ve public, internal y protected internal.
internal static class Taller
{
    public static string Etiqueta(Concesionario c)
    {
        // _ = c.Comision(100m);              // ❌ CS0122: protected exige ser derivada
        // _ = c.AplicarRebajaFabrica(100m);  // ❌ CS0122: private protected también exige ser derivada
        return $"{c.CodigoInterno} (descuento máx. {c.DescuentoMaximo:P0})";   // internal ✅ · protected internal ✅
    }
}
