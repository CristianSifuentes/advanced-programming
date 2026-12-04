using AutoShop.Store.Busqueda;

namespace AutoShop.Store;

public sealed record Oferta(VehiculoMotorizado Vehiculo, decimal Precio)
{
    public override string ToString() => $"{Vehiculo.Marca} {Vehiculo.Modelo} {Precio:N0} €";
}

// Lección 27 · Un IComparer<T>: "cómo se ordenan dos ofertas". Lo usan Sort y BinarySearch.
// Devuelve < 0 si x va antes, 0 si da igual, > 0 si x va después.
public sealed class ComparadorPorPrecio : IComparer<Oferta>
{
    public static readonly ComparadorPorPrecio Instancia = new();

    public int Compare(Oferta? x, Oferta? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }
        if (x is null)
        {
            return -1;   // null primero, como hace .NET
        }
        if (y is null)
        {
            return 1;
        }

        return x.Precio.CompareTo(y.Precio);
    }
}

// Lección 27 · Una List<T> que se mantiene SIEMPRE ORDENADA por precio.
//
// List<T> es un array que crece solo. Acceso por índice O(1); Add al final O(1) (amortizado);
// Insert y RemoveAt en medio O(n), porque desplazan lo que hay detrás.
// Aquí se busca la posición con BinarySearch (O(log n), solo vale si la lista ESTÁ ordenada) y se
// inserta ahí. Así nunca hace falta llamar a Sort, y "las N más baratas" son las N primeras.
public sealed class Catalogo
{
    private readonly List<Oferta> _ofertas = [];

    // AsReadOnly, no 'IReadOnlyList<Oferta> => _ofertas' (eso dejaría hacer cast a List y modificarla).
    public IReadOnlyList<Oferta> Ofertas => _ofertas.AsReadOnly();

    public int Count => _ofertas.Count;

    public Oferta this[int posicion] => _ofertas[posicion];

    public int Publicar(Oferta oferta)
    {
        ArgumentNullException.ThrowIfNull(oferta);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(oferta.Precio);

        // BinarySearch devuelve el índice si encuentra un igual; si no, el COMPLEMENTO (~) del índice
        // donde debería ir. Con ~ se recupera la posición de inserción.
        int posicion = _ofertas.BinarySearch(oferta, ComparadorPorPrecio.Instancia);
        if (posicion < 0)
        {
            posicion = ~posicion;
        }

        _ofertas.Insert(posicion, oferta);
        return posicion;
    }

    // RemoveAll(predicado): quita TODOS los que cumplen la condición, en una sola pasada (O(n)),
    // y devuelve cuántos. (No "elimina todos los elementos": eso es Clear.)
    public int RetirarSi(Predicate<Oferta> condicion) => _ofertas.RemoveAll(condicion);

    // GetRange copia un tramo a una lista nueva. Math.Min evita ArgumentException si hay menos.
    public List<Oferta> MasBaratas(int cuantas) => _ofertas.GetRange(0, Math.Min(cuantas, _ofertas.Count));

    // Find: el PRIMERO que cumple (o null). Como está ordenada, es la más barata de esa marca.
    public Oferta? MasBarataDe(string marca) =>
        _ofertas.Find(o => o.Vehiculo.Marca.Equals(marca, StringComparison.OrdinalIgnoreCase));

    public bool HayPorDebajoDe(decimal precio) => _ofertas.Count > 0 && _ofertas[0].Precio < precio;

    // Avanzado 03 · El catálogo acepta un filtro construido con lambdas. Como la lista ya está ordenada
    // por precio, el resultado también lo está.
    public IReadOnlyList<Oferta> Buscar(FiltroOfertas filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return [.. filtro.Aplicar(_ofertas)];
    }
}
