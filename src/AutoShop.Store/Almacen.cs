using System.Runtime.InteropServices;

namespace AutoShop.Store;

// Lección 28 · Un DICCIONARIO del dominio: el stock de recambios por referencia.
//
// Dictionary<TKey, TValue> = tabla hash. Para buscar una clave:
//   1. calcula clave.GetHashCode()          → un número
//   2. ese número elige un "cubo" (bucket)  → normalmente con 0 o 1 elementos
//   3. compara con Equals solo los de ese cubo
// Por eso buscar, añadir y quitar son O(1) de media, tenga 10 claves o 10 millones.
public sealed class Almacen
{
    // El comparador decide qué claves son "la misma": "PF-123" y "pf-123" aquí lo son.
    private readonly Dictionary<string, int> _stock = new(StringComparer.OrdinalIgnoreCase);

    // AsReadOnly (.NET 7): vista de solo lectura, como con las listas (lección 27).
    public IReadOnlyDictionary<string, int> Stock => _stock.AsReadOnly();

    public int Referencias => _stock.Count;

    public int Entrada(string referencia, int unidades)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(referencia);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unidades);

        // Lo habitual sería:
        //   _stock[referencia] = _stock.GetValueOrDefault(referencia) + unidades;   ← DOS búsquedas
        // GetValueRefOrAddDefault hace UNA: devuelve una referencia (ref, lección 23) a la casilla del
        // valor dentro del diccionario, creándola a 0 si no existía. Se suma directamente ahí.
        // (El 'out _' sería un bool "¿ya existía?". Ojo: no se puede añadir ni quitar nada mientras se usa
        // esa ref, porque el diccionario podría mover sus arrays internos.)
        ref int actual = ref CollectionsMarshal.GetValueRefOrAddDefault(_stock, referencia, out _);
        actual += unidades;
        return actual;
    }

    public Resultado<int> Salida(string referencia, int unidades)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unidades);

        // TryGetValue: comprobar y leer en UNA búsqueda (ContainsKey + indexador son dos).
        if (!_stock.TryGetValue(referencia, out int disponibles))
        {
            return Resultado<int>.Error($"No hay ninguna referencia '{referencia}'.");
        }
        if (disponibles < unidades)
        {
            return Resultado<int>.Error($"Solo quedan {disponibles} de '{referencia}'.");
        }

        int quedan = disponibles - unidades;
        if (quedan == 0)
        {
            _stock.Remove(referencia);    // Remove de una clave que no existe NO lanza: devuelve false
        }
        else
        {
            _stock[referencia] = quedan;  // el indexador SUSTITUYE si existe (y añade si no)
        }

        return quedan;
    }

    // GetValueOrDefault: 0 si no está, sin excepción (el indexador lanzaría KeyNotFoundException).
    public int Unidades(string referencia) => _stock.GetValueOrDefault(referencia);
}
