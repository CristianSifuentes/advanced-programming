using System.Reflection;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 16 del curso · Indexers (indexadores)
// https://www.netmentor.es/entrada/indexer-csharp
//
// Un indexador deja usar un objeto "como si fuera un array": objeto[índice].
// Se declara con 'this' y parámetros entre corchetes; tiene get y/o set como una propiedad.
//
// En el proyecto:
//   RegistroInspeccion.this[int]          get/set (ya existía, lección 4: indexadores en interfaces)
//   Garaje<T>.this[int]                   solo get (lección 15)
//   Parking.this[int, int]                dos dimensiones, con validación en el set
//   Parking.this[string]                  sobrecarga: "P2-05"
//   Parking.this[int]                     solo lectura, devuelve una copia de la planta
//   FichaFabricante.this[string]          la alternativa tipada a dynamic (lección 14)
// ============================================================================
public static class Leccion16Indexers
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 16 · Indexers ===");

        Paso1DosDimensionesYSobrecarga();
        Paso2SoloLectura();
        Paso3IndexadorFrenteADynamic();
        Paso4IndexYRange();
        Paso5PorDentro();
    }

    // Paso 1: parking[planta, plaza] y parking["P2-05"] apuntan al mismo sitio.
    private static void Paso1DosDimensionesYSobrecarga()
    {
        Console.WriteLine("\n--- Paso 1: dos dimensiones y sobrecarga ---");
        Parking parking = new("Parking Centro", plantas: 2, plazasPorPlanta: 5);

        Moto moto = new("Yamaha", "Tracer 9", 230m, 2, 119m, "Gasolina", 890);
        Coche coche = new("Renault", "Clio", 180m, 4, 90m, "Gasolina", "Delantera");

        parking[1, 3] = moto;          // set con (int, int)
        parking["P2-05"] = coche;      // set con string → reutiliza el de (int, int)

        Console.WriteLine($"parking[\"P1-03\"] → {parking["P1-03"]?.Marca}");   // get con string
        Console.WriteLine($"parking[2, 5]    → {parking[2, 5]?.Marca}");        // get con (int, int)
        Console.WriteLine($"Plazas libres: {parking.Libres}");

        // El set valida: no se aparca encima de otro vehículo.
        try
        {
            parking[1, 3] = coche;
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"parking[1, 3] = coche → {ex.Message}");
        }

        // Y traduce/valida los índices: el cliente piensa en plantas 1..2, no en 0..1.
        try
        {
            _ = parking[3, 1];
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"parking[3, 1] → {ex.ParamName}: {ex.Message.Split(" (")[0]}");
        }

        parking[1, 3] = null;   // dejar libre: value = null
        Console.WriteLine($"Tras sacar la moto, libres: {parking.Libres}");
    }

    // Paso 2: un indexador con solo get que devuelve una copia.
    private static void Paso2SoloLectura()
    {
        Console.WriteLine("\n--- Paso 2: indexador de solo lectura ---");
        Parking parking = new("Parking Norte", 1, 3);
        parking[1, 2] = new Moto("Honda", "PCX", 110m, 2, 12m, "Gasolina", 125);

        Vehiculo?[] planta1 = parking[1];   // this[int]: la planta entera
        Console.WriteLine($"Planta 1: {string.Join(" | ", planta1.Select(v => v?.Marca ?? "libre"))}");

        planta1[0] = new Coche();           // modifico la COPIA...
        Console.WriteLine($"Tras tocar la copia, plaza 1 sigue: {parking[1, 1]?.Marca ?? "libre"}");   // ...no el parking
        // parking[1] = planta1;            // ❌ CS0200: este indexador no tiene set
    }

    // Paso 3: el mismo dato con dynamic (lección 14) y con un indexador tipado.
    private static void Paso3IndexadorFrenteADynamic()
    {
        Console.WriteLine("\n--- Paso 3: indexador por string frente a dynamic ---");
        FichaFabricante ficha = new("par=124;peso=195;asiento=830");

        decimal peso = ficha["PESO"];   // tipado: decimal; ignora mayúsculas
        Console.WriteLine($"ficha[\"PESO\"] = {peso} (tipo {peso.GetType().Name})");

        try
        {
            _ = ficha["altura"];
        }
        catch (KeyNotFoundException ex)
        {
            Console.WriteLine($"ficha[\"altura\"] → {ex.Message}");
        }

        Console.WriteLine(ficha.TryGet("asiento", out decimal asiento)
            ? $"TryGet(\"asiento\") → {asiento} mm"
            : "sin asiento");
    }

    // Paso 4: ^ y .. funcionan en RegistroInspeccion sin escribir indexadores nuevos.
    private static void Paso4IndexYRange()
    {
        Console.WriteLine("\n--- Paso 4: Index (^) y Range (..) implícitos ---");
        RegistroInspeccion registro = new();
        registro.Agregar("Neumáticos");
        registro.Agregar("Frenos");
        registro.Agregar("Luces");
        registro.Agregar("Aceite");

        Console.WriteLine($"registro[^1]   → {registro[^1]}");                       // registro[registro.Count - 1]
        Console.WriteLine($"registro[1..3] → {string.Join(", ", registro[1..3])}");  // registro.Slice(1, 2)
        registro[^1] = "Aceite cambiado";                                           // también con set
        Console.WriteLine($"Tras registro[^1] = ...: {registro[3]}");
        // Se apoya en Count y Slice: si se quitan de RegistroInspeccion, estas líneas dejan de compilar.
    }

    // Paso 5: qué genera el compilador.
    private static void Paso5PorDentro()
    {
        Console.WriteLine("\n--- Paso 5: indexadores por dentro ---");

        // Un indexador es una propiedad con parámetros. Su nombre en IL es "Item" (o el de [IndexerName]).
        foreach (PropertyInfo p in typeof(Parking).GetProperties().Where(p => p.GetIndexParameters().Length > 0))
        {
            string parametros = string.Join(", ", p.GetIndexParameters().Select(i => i.ParameterType.Name));
            Console.WriteLine($"Parking.{p.Name}[{parametros}] → get: {p.CanRead}, set: {p.CanWrite}");
        }

        DefaultMemberAttribute? defecto = typeof(RegistroInspeccion).GetCustomAttribute<DefaultMemberAttribute>();
        Console.WriteLine($"RegistroInspeccion [DefaultMember(\"{defecto?.MemberName}\")] · Parking [DefaultMember(\"{typeof(Parking).GetCustomAttribute<DefaultMemberAttribute>()?.MemberName}\")]");
        // Por eso desde reflexión se lee con GetProperty("Item") y la llamada en IL es get_Item(...).
    }
}

// ============================================================================
// Laboratorio de errores (lección 16)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0106: un indexador no puede ser static (lo dice el artículo, y sigue siendo así) ---
// internal sealed class LabIndexers1
// {
//     public static string this[int i] => "x";
// }

// --- 2 · CS0111: dos indexadores con los mismos parámetros (el tipo de retorno no cuenta) ---
// internal sealed class LabIndexers2
// {
//     public int this[int i] => i;
//     public string this[int i] => "";
// }

// --- 3 · CS0102: el indexador ya ocupa el nombre "Item" ---
// internal sealed class LabIndexers3
// {
//     public int this[int i] => i;
//     public int Item { get; set; }
// }

// --- 4 · CS0021: no se puede usar [] en un tipo sin indexador ---
// internal static class LabIndexers4
// {
//     public static object? Probar(Moto moto) => moto[0];
// }

// --- 5 · CS0668: todos los indexadores de un tipo deben tener el mismo [IndexerName] ---
// internal sealed class LabIndexers5
// {
//     [System.Runtime.CompilerServices.IndexerName("Plaza")] public int this[int i] => i;
//     public int this[string s] => 0;
// }

// --- 6 · CS1551: un indexador necesita al menos un parámetro ---
// internal sealed class LabIndexers6
// {
//     public int this[] => 0;
// }
