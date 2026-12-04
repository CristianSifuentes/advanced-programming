using System.Globalization;
using System.Runtime.CompilerServices;

namespace AutoShop.Store;

// Lección 16 · Indexadores (indexers).
//
// Un parking de varias plantas. Se accede a cada plaza como a un array, pero el objeto decide
// qué pasa al leer y al escribir (validaciones, traducción de índices...). Un "array virtual".
//
//   parking[1, 3]       → indexador de DOS dimensiones (planta, plaza)
//   parking["P2-05"]    → SOBRECARGA del indexador con otro tipo de índice (string)
//
// Por debajo un indexador es una PROPIEDAD con parámetros llamada "Item": el compilador genera
// get_Item(int, int) y set_Item(int, int, Vehiculo) y marca la clase con [DefaultMember("Item")].
// Con [IndexerName] se cambia ese nombre (aquí "Plaza"); solo se nota desde otros lenguajes o
// con reflexión. Por eso una clase con indexador no puede tener además una propiedad "Item" (CS0102).
public sealed class Parking
{
    // Array multidimensional (rectangular): una sola reserva de memoria Plantas × Plazas.
    private readonly Vehiculo?[,] _plazas;

    public string Nombre { get; }
    public int Plantas => _plazas.GetLength(0);
    public int PlazasPorPlanta => _plazas.GetLength(1);

    public Parking(string nombre, int plantas, int plazasPorPlanta)
    {
        Nombre = nombre;
        _plazas = new Vehiculo?[
            Validar.MayorQueCero(plantas, nameof(plantas)),
            Validar.MayorQueCero(plazasPorPlanta, nameof(plazasPorPlanta))];
    }

    // Indexador de DOS parámetros, numerados como los ve un cliente: planta 1..N, plaza 1..M.
    // El indexador TRADUCE a los índices del array (0..N-1): quien lo usa no ve esa diferencia.
    [IndexerName("Plaza")]
    public Vehiculo? this[int planta, int plaza]
    {
        get => _plazas[Fila(planta), Columna(plaza)];
        set
        {
            ref Vehiculo? hueco = ref _plazas[Fila(planta), Columna(plaza)];

            // Regla de negocio en el set (encapsulamiento, lección 3): no se aparca encima de otro.
            // value = null significa "dejar libre la plaza", y eso siempre se permite.
            if (value is not null && hueco is not null)
            {
                throw new InvalidOperationException(
                    $"La plaza P{planta}-{plaza:00} ya está ocupada por {hueco.Marca} {hueco.Modelo}.");
            }

            hueco = value;   // 'value' es el valor que va a la derecha del '=' (como en las propiedades)
        }
    }

    // SOBRECARGA: mismo nombre (this), distinto tipo de parámetro. Se reutiliza el de arriba.
    // Formato "P{planta}-{plaza}", por ejemplo "P2-05".
    // Todas las sobrecargas deben llevar el MISMO [IndexerName]: si una lo cambia y otra no, CS0668
    // (en IL son sobrecargas de una sola propiedad, así que tienen que llamarse igual).
    [IndexerName("Plaza")]
    public Vehiculo? this[string codigo]
    {
        get
        {
            (int planta, int plaza) = Traducir(codigo);
            return this[planta, plaza];
        }
        set
        {
            (int planta, int plaza) = Traducir(codigo);
            this[planta, plaza] = value;
        }
    }

    // Indexador de SOLO LECTURA (solo get) por planta: devuelve una COPIA de la fila,
    // así nadie puede modificar el array interno a través de él.
    [IndexerName("Plaza")]
    public Vehiculo?[] this[int planta]
    {
        get
        {
            int fila = Fila(planta);
            Vehiculo?[] copia = new Vehiculo?[PlazasPorPlanta];
            for (int i = 0; i < copia.Length; i++)
            {
                copia[i] = _plazas[fila, i];
            }
            return copia;
        }
    }

    // Lección 21 · Patrón de TUPLA en un switch: se decide por DOS datos a la vez.
    // (combustible, ruedas) se construye al vuelo y cada caso es un patrón por posición;
    // '_' = "cualquier valor". Se evalúan en orden: gana el primero que encaja.
    public static decimal TarifaHora(Vehiculo vehiculo) =>
        ((vehiculo as VehiculoMotorizado)?.TipoCombustible, vehiculo.NumeroRuedas) switch
        {
            ("Eléctrico", _) => 0m,          // eléctricos gratis, tengan las ruedas que tengan
            (_, 2) => 1.00m,                 // motos
            (_, 3 or 4) => 2.50m,            // triciclos y coches
            (_, > 4) => 6.00m,               // camiones
            _ => throw new ArgumentOutOfRangeException(nameof(vehiculo), "Vehículo sin tarifa."),
        };

    public int Libres
    {
        get
        {
            int libres = 0;
            foreach (Vehiculo? v in _plazas)   // foreach recorre un array 2D fila a fila
            {
                if (v is null)
                {
                    libres++;
                }
            }
            return libres;
        }
    }

    private int Fila(int planta) =>
        planta >= 1 && planta <= Plantas
            ? planta - 1
            : throw new ArgumentOutOfRangeException(nameof(planta), $"{Nombre} tiene plantas de 1 a {Plantas}.");

    private int Columna(int plaza) =>
        plaza >= 1 && plaza <= PlazasPorPlanta
            ? plaza - 1
            : throw new ArgumentOutOfRangeException(nameof(plaza), $"{Nombre} tiene plazas de 1 a {PlazasPorPlanta}.");

    // "P2-05" → (2, 5). La forma de las tuplas se ve en la lección 21.
    private static (int Planta, int Plaza) Traducir(string codigo)
    {
        string[] partes = codigo.TrimStart('P', 'p').Split('-');
        if (partes.Length != 2
            || !int.TryParse(partes[0], NumberStyles.None, CultureInfo.InvariantCulture, out int planta)
            || !int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out int plaza))
        {
            throw new FormatException($"Código de plaza inválido: '{codigo}'. Formato esperado: P2-05.");
        }
        return (planta, plaza);
    }
}
