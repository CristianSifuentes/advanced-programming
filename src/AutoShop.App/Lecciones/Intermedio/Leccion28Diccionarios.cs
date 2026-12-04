using System.Collections.Frozen;
using System.Diagnostics;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 28 del curso · Diccionarios (Dictionary<TKey, TValue>)
// https://www.netmentor.es/entrada/diccionarios-csharp
//
// Pares clave → valor con claves ÚNICAS. Buscar por clave es O(1) de media (tabla hash).
//
// En el proyecto:
//   Almacen                         stock de recambios: Dictionary<string, int> sin distinguir mayúsculas
//   RepositorioVehiculosEnMemoria   ahora Dictionary<Matricula, ...>: arregla un fallo real (paso 3)
//
// Correcciones al artículo:
//   - Remove(clave) con una clave que no existe NO lanza: devuelve false.
//   - Para actualizar no hace falta ContainsKey: dict[clave] = valor añade o sustituye. Y
//     ContainsKey + dict[clave] son DOS búsquedas; TryGetValue es una.
//   - ElementAt(posición) funciona (es LINQ: recorre hasta esa posición, O(n)), pero un Dictionary
//     NO garantiza ningún orden. Paso 2.
// ============================================================================
public static class Leccion28Diccionarios
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 28 · Diccionarios ===");

        Paso1Almacen();
        Paso2LoQueElArticuloNoDice();
        Paso3LaClaveImporta();
        Paso4PorDentro();
        Paso5Construir();
    }

    // Paso 1: el almacén de recambios.
    private static void Paso1Almacen()
    {
        Console.WriteLine("\n--- Paso 1: Almacen (stock por referencia) ---");
        Almacen almacen = new();
        almacen.Entrada("PF-123", 8);      // pastillas de freno
        almacen.Entrada("FA-900", 3);      // filtro de aceite
        Console.WriteLine($"Entrada pf-123 +4 → {almacen.Entrada("pf-123", 4)} (misma clave: el comparador ignora mayúsculas)");

        foreach (string referencia in new[] { "FA-900", "PF-123", "XX-000" })
        {
            Resultado<int> r = almacen.Salida(referencia, 3);
            Console.WriteLine($"  Salida {referencia} ×3 → {(r.Exito ? $"quedan {r.Valor}" : r.Errores[0])}");
        }

        Console.WriteLine($"Unidades(\"FA-900\") = {almacen.Unidades("FA-900")} (llegó a 0 y se quitó) · referencias: {almacen.Referencias}");
        // Recorrer da KeyValuePair<TKey, TValue>, que se puede deconstruir (lección 21).
        foreach ((string referencia, int unidades) in almacen.Stock)
        {
            Console.WriteLine($"  {referencia}: {unidades}");
        }
    }

    // Paso 2: indexador, Remove y orden.
    private static void Paso2LoQueElArticuloNoDice()
    {
        Console.WriteLine("\n--- Paso 2: indexador, Remove y orden ---");
        Dictionary<string, string> capitales = new()
        {
            ["Aragón"] = "Zaragoza",          // inicializador con indexador: si se repite, SUSTITUYE
            ["Navarra"] = "Pamplona",
        };

        try
        {
            _ = capitales["Asturias"];
        }
        catch (KeyNotFoundException)
        {
            Console.WriteLine("capitales[\"Asturias\"] (no existe) → KeyNotFoundException al LEER");
        }

        capitales["Asturias"] = "Oviedo";     // al ESCRIBIR no lanza: la añade
        capitales["Aragón"] = "Zaragoza (actualizada)";
        Console.WriteLine($"Escribir con el indexador: {capitales.Count} entradas, sin ContainsKey");
        Console.WriteLine($"Add de una clave repetida lanza; TryAdd no: TryAdd(\"Navarra\") → {capitales.TryAdd("Navarra", "Tudela")}");
        Console.WriteLine($"Remove(\"Cantabria\") (no existe) → {capitales.Remove("Cantabria")} (no lanza)");

        // Remove con out: quitar y recuperar el valor en una sola operación.
        if (capitales.Remove("Navarra", out string? capital))
        {
            Console.WriteLine($"Remove(\"Navarra\", out capital) → quitada, era {capital}");
        }

        // El orden: tras quitar, la siguiente clave nueva reutiliza el hueco libre.
        capitales["Galicia"] = "Santiago";
        Console.WriteLine($"Orden al recorrer: {string.Join(", ", capitales.Keys)} · ElementAt(1) = {capitales.ElementAt(1).Key}");
        Console.WriteLine("  Galicia se añadió la última, pero no sale la última: ocupó el hueco de Navarra.");
        // Si el orden importa: SortedDictionary (por clave) u OrderedDictionary<TKey, TValue> (.NET 9, por inserción).
    }

    // Paso 3: qué es "la misma clave" lo deciden GetHashCode y Equals (o el comparador).
    private static void Paso3LaClaveImporta()
    {
        Console.WriteLine("\n--- Paso 3: la clave importa ---");

        // a) El fallo que tenía RepositorioVehiculosEnMemoria con claves string.
        Dictionary<string, string> conString = new(StringComparer.OrdinalIgnoreCase) { ["1234 BCD"] = "Seat Ibiza" };
        Console.WriteLine($"Clave string (OrdinalIgnoreCase): buscar \"1234bcd\" → {conString.GetValueOrDefault("1234bcd") ?? "no encontrado"}");

        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"));
        Console.WriteLine($"Clave Matricula: Buscar(\"1234bcd\") → {repositorio.Buscar("1234bcd")?.Modelo} · Buscar(\"1234-bcd\") → {repositorio.Buscar("1234-bcd")?.Modelo}");

        // b) Un objeto como clave: Cliente compara por NIF (lección 24). Dos objetos distintos con el
        //    mismo NIF son la MISMA clave.
        Dictionary<Cliente, List<string>> vehiculosPorCliente = new();
        vehiculosPorCliente[new Cliente("12345678Z", "Lucía")] = ["Seat Ibiza"];
        bool encontrado = vehiculosPorCliente.TryGetValue(new Cliente("12345678z", "Lucía Pardo"), out List<string>? suyos);
        Console.WriteLine($"Otro objeto Cliente con el mismo NIF → encontrado: {encontrado}, {suyos?[0]}");

        // c) Clave MUTABLE: si cambia lo que usa GetHashCode, el diccionario la busca en otro cubo.
        ClaveMutable clave = new() { Codigo = "A" };
        Dictionary<ClaveMutable, int> d = new() { [clave] = 1 };
        clave.Codigo = "B";
        Console.WriteLine($"Clave mutable cambiada → ContainsKey(la misma clave): {d.ContainsKey(clave)} · Count: {d.Count} (la entrada sigue ahí, perdida)");
        // Por eso las claves deben ser inmutables: string, Matricula, Cliente (Nif solo tiene get).
    }

    // Paso 4: por dentro. Si GetHashCode reparte mal, todo cae en el mismo cubo y buscar es O(n).
    private static void Paso4PorDentro()
    {
        Console.WriteLine("\n--- Paso 4: por dentro (hash y cubos) ---");
        const int cantidad = 5_000;

        Console.WriteLine($"  Hash bueno: {Medir(i => new ClaveConHash(i, BuenHash: true)):F1} ms · " +
                          $"hash constante: {Medir(i => new ClaveConHash(i, BuenHash: false)):F1} ms ({cantidad:N0} Add + {cantidad:N0} búsquedas)");
        // Con hash constante, cada Add compara con TODAS las anteriores: n²/2 = 12,5 millones de Equals.

        double Medir(Func<int, ClaveConHash> crear)
        {
            Stopwatch reloj = Stopwatch.StartNew();
            Dictionary<ClaveConHash, int> dic = new();
            for (int i = 0; i < cantidad; i++)
            {
                dic.Add(crear(i), i);
            }
            for (int i = 0; i < cantidad; i++)
            {
                _ = dic[crear(i)];
            }
            return reloj.Elapsed.TotalMilliseconds;
        }
    }

    // Paso 5: construir diccionarios desde otras colecciones, y la versión "congelada".
    private static void Paso5Construir()
    {
        Console.WriteLine("\n--- Paso 5: ToDictionary, GroupBy y FrozenDictionary ---");
        List<Oferta> ofertas =
        [
            new(new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"), 14_000m),
            new(new Coche("Seat", "León", 220m, 4, 150m, "Diésel", "Delantera"), 24_000m),
            new(new Moto("Honda", "PCX", 110m, 2, 12m, "Gasolina", 125), 3_900m),
        ];

        try
        {
            _ = ofertas.ToDictionary(o => o.Vehiculo.Marca);
        }
        catch (ArgumentException)
        {
            Console.WriteLine("ToDictionary(marca) con dos Seat → ArgumentException (clave repetida)");
        }

        // Si una clave tiene varios valores: agrupar primero.
        Dictionary<string, decimal> mediaPorMarca = ofertas
            .GroupBy(o => o.Vehiculo.Marca)
            .ToDictionary(g => g.Key, g => g.Average(o => o.Precio));
        Console.WriteLine($"Precio medio por marca: {string.Join(", ", mediaPorMarca.Select(kv => $"{kv.Key} {kv.Value:N0} €"))}");

        // FrozenDictionary (.NET 8): para datos que se crean una vez y se leen muchísimas (configuración,
        // tablas fijas). Tarda más en crearse porque elige la mejor forma de buscar para ESAS claves.
        FrozenDictionary<string, decimal> ivaPorTipo = new Dictionary<string, decimal>
        {
            ["general"] = 0.21m,
            ["reducido"] = 0.10m,
            ["superreducido"] = 0.04m,
        }.ToFrozenDictionary();
        Console.WriteLine($"FrozenDictionary: IVA general {ivaPorTipo["general"]:P0} · tipo real {ivaPorTipo.GetType().Name}");
        // Varios hilos escribiendo a la vez: ConcurrentDictionary (como ConcurrentQueue, lección 25).
    }
}

// --- Tipos solo para la demostración ---

internal sealed class ClaveMutable
{
    public string Codigo { get; set; } = "";
    public override bool Equals(object? obj) => obj is ClaveMutable otra && otra.Codigo == Codigo;
    public override int GetHashCode() => Codigo.GetHashCode(StringComparison.Ordinal);
}

internal readonly record struct ClaveConHash(int Id, bool BuenHash)
{
    public bool Equals(ClaveConHash otra) => Id == otra.Id;
    public override int GetHashCode() => BuenHash ? Id : 42;   // 42: todas al mismo cubo
}

// ============================================================================
// Laboratorio de errores (lección 28)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0030: recorrer un diccionario da pares, no claves ---
// internal static class LabDiccionarios1
// {
//     public static void Probar(Dictionary<string, int> stock) { foreach (string referencia in stock) { } }
// }
// Solución: foreach (string referencia in stock.Keys)  ·  foreach ((string r, int u) in stock)

// --- 2 · CS0200: IReadOnlyDictionary no deja escribir ---
// internal static class LabDiccionarios2
// {
//     public static void Probar(Almacen almacen) => almacen.Stock["PF-123"] = 0;
// }

// --- 3 · CS7036: Add necesita clave Y valor ---
// internal static class LabDiccionarios3
// {
//     public static void Probar(Dictionary<string, int> stock) => stock.Add("PF-123");
// }

// --- 4 · CS1503: la clave es del tipo declarado: un string no es una Matricula ---
// internal static class LabDiccionarios4
// {
//     public static bool Probar(Dictionary<Matricula, Coche> coches) => coches.ContainsKey("1234 BCD");
// }
// Por qué: string → Matricula es una conversión EXPLÍCITA (lección 22). Al revés sí compilaría (Matricula → string es implícita).
