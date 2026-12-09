using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AutoShop.Store;
using AutoShop.Store.Extensions;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 21 del curso · Tuple y ValueTuple
// https://www.netmentor.es/entrada/tuple-valuetuple
//
//                   Tuple<T1, T2>  (.NET 4)          ValueTuple / (T1, T2)  (C# 7)
//   Qué es          clase (heap, referencia)         struct (valor, sin reserva en el heap)
//   Campos          Item1, Item2 de solo lectura     Item1, Item2 MUTABLES + nombres propios
//   Nombres         no                               sí, pero solo para el COMPILADOR
//   Sintaxis        Tuple.Create("a", 1)             ("a", 1)
//
// Hoy, salvo código antiguo, siempre ValueTuple. En el proyecto:
//   VehiculoExtensions.RangoVelocidades → devuelve (decimal Minima, decimal Maxima)
//   Vehiculo.Deconstruct                → var (marca, modelo) = moto;
//   Parking.TarifaHora                  → switch con patrón de tupla
//   Parking.Traducir (lección 16)       → (int Planta, int Plaza)
// ============================================================================
public static class Leccion21Tuplas
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 21 · Tuplas ===");

        Paso1TupleFrenteAValueTuple();
        Paso2DevolverVariosValores();
        Paso3Deconstruir();
        Paso4PatronesDeTupla();
        Paso5LosNombresNoExisten();
    }

    // Paso 1: las dos tuplas del artículo, y lo que las diferencia de verdad.
    private static void Paso1TupleFrenteAValueTuple()
    {
        Console.WriteLine("\n--- Paso 1: Tuple frente a ValueTuple ---");

        Tuple<string, string, int> antigua = Tuple.Create("Audi", "A3", 2008);
        (string Marca, string Modelo, int Anio) moderna = ("Derbi", "Variant", 1980);

        Console.WriteLine($"Tuple:      {antigua.Item1} {antigua.Item2} {antigua.Item3} → clase: {antigua.GetType().IsClass}");
        Console.WriteLine($"ValueTuple: {moderna.Marca} {moderna.Modelo} {moderna.Anio} → struct: {moderna.GetType().IsValueType}");

        // ValueTuple es MUTABLE (campos públicos); Tuple no.
        moderna.Anio = 1985;
        // antigua.Item3 = 2010;           // ❌ CS0200: Item3 es de solo lectura
        Console.WriteLine($"moderna.Anio = 1985 → {moderna}");

        // Al ser struct, asignar COPIA (lección 23, valor frente a referencia).
        (string Marca, string Modelo, int Anio) copia = moderna;
        copia.Marca = "Bultaco";
        Console.WriteLine($"Tras cambiar la copia: original {moderna.Marca}, copia {copia.Marca}");

        // == compara elemento a elemento (C# 7.3). Los NOMBRES no cuentan.
        (string Fabricante, string Version, int Year) otra = ("Derbi", "Variant", 1985);
        Console.WriteLine($"moderna == otra (nombres distintos, mismos valores): {moderna == otra}");

        // Intercambiar dos variables sin una temporal.
        decimal a = 1m, b = 2m;
        (a, b) = (b, a);
        Console.WriteLine($"Swap con tuplas: a = {a}, b = {b}");

        // El artículo dice "máximo 8 elementos". Con la sintaxis (…) no hay límite práctico:
        // a partir del 8.º, el compilador anida otra tupla en el campo Rest.
        #pragma warning disable IDE0008 // Avanzado 20: escribir el tipo de 10 elementos no aporta nada
        var diez = (1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
        #pragma warning restore IDE0008
        Console.WriteLine($"Tupla de 10: Item10 = {diez.Item10} · tipo de Rest: {diez.Rest.GetType().Name}");
    }

    // Paso 2: el uso principal: devolver varios valores de un método.
    private static void Paso2DevolverVariosValores()
    {
        Console.WriteLine("\n--- Paso 2: devolver varios valores ---");
        List<Vehiculo> flota =
        [
            new Moto("Vespa", "GTS", 125m, 2, 23m, "Gasolina", 278),
            new Coche("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"),
            new Camion("Volvo", "FH", 110m, 500m, "Diésel", 20000m, 3),
        ];

        (decimal Minima, decimal Maxima) rango = flota.RangoVelocidades();
        Console.WriteLine($"Velocidades entre {rango.Minima} y {rango.Maxima} km/h");

        // Comparación con las alternativas de siempre:
        //   void Rango(IEnumerable<Vehiculo> f, out decimal min, out decimal max)   → incómodo y no vale en async
        //   class RangoResultado { ... }                                           → una clase para una línea
        //   new { Min = ..., Max = ... }                                           → no se puede devolver (lección 10)

        // Tuplas en LINQ: como un tipo anónimo, pero se pueden devolver y pasar a otros métodos.
        List<(string Marca, decimal Tarifa)> tarifas = flota.Select(v => (v.Marca, Parking.TarifaHora(v))).ToList();
        Console.WriteLine($"Tarifas: {string.Join(", ", tarifas.Select(t => $"{t.Marca} {t.Tarifa:F2} €/h"))}");
        // Nombres inferidos (C# 7.1): (v.Marca, ...) llama "Marca" al primer elemento, como un anónimo.
    }

    // Paso 3: deconstruir tuplas, records y clases propias.
    private static void Paso3Deconstruir()
    {
        Console.WriteLine("\n--- Paso 3: deconstrucción ---");
        Moto moto = new("Honda", "CB650R", 210m, 2, 94m, "Gasolina", 649);

        // a) Una clase con Deconstruct (Vehiculo, en este proyecto).
        #pragma warning disable IDE0008 // Avanzado 20: la lección enseña la deconstrucción con var
        var (marca, modelo) = moto;
        #pragma warning restore IDE0008
        Console.WriteLine($"var (marca, modelo) = moto → {marca} / {modelo}");

        (string m, _, decimal maxima) = moto;   // la sobrecarga de 3; '_' descarta el modelo
        Console.WriteLine($"(m, _, maxima) = moto → {m}, {maxima} km/h");

        // b) Un record posicional: Deconstruct generado por el compilador.
        (string tipo, string marcaResumen, decimal mph) = moto.ToResumen();
        Console.WriteLine($"ResumenVehiculo deconstruido → {tipo}, {marcaResumen}, {mph} mph");

        // c) En un foreach, sobre una lista de tuplas.
        foreach ((string clave, decimal valor) in new[] { ("par", 124m), ("peso", 195m) })
        {
            Console.WriteLine($"  {clave} = {valor}");
        }
    }

    // Paso 4: patrones de tupla en un switch (Parking.TarifaHora).
    private static void Paso4PatronesDeTupla()
    {
        Console.WriteLine("\n--- Paso 4: switch con patrones de tupla ---");
        Vehiculo[] vehiculos =
        [
            new Moto("Zero", "SR/F", 200m, 2, 110m, "Eléctrico", 1),
            new Moto("Yamaha", "MT-07", 214m, 2, 73m, "Gasolina", 689),
            new Coche("Tesla", "Model Y", 217m, 4, 299m, "Eléctrico", "Total"),
            new Triciclo("Piaggio", "Ape", 60m, 9m, "Gasolina", "Moto"),
            new Camion("Scania", "R450", 110m, 450m, "Diésel", 24000m, 3),
        ];

        foreach (Vehiculo v in vehiculos)
        {
            Console.WriteLine($"  {v.Marca,-8} → {Parking.TarifaHora(v):F2} €/h");
        }
    }

    // Paso 5: los nombres de una tupla solo existen al compilar.
    private static void Paso5LosNombresNoExisten()
    {
        Console.WriteLine("\n--- Paso 5: los nombres son solo para el compilador ---");
        (decimal Minima, decimal Maxima) rango = (100m, 250m);

        // a) Para el CLR es un ValueTuple<decimal, decimal> con campos Item1 e Item2.
        Console.WriteLine($"Campos reales: {string.Join(", ", rango.GetType().GetFields().Select(f => f.Name))}");

        // b) Los nombres viajan en un atributo del MÉTODO (para que otros ensamblados los vean al compilar).
        MethodInfo metodo = typeof(VehiculoExtensions).GetMethod(nameof(VehiculoExtensions.RangoVelocidades))!;
        TupleElementNamesAttribute? nombres = metodo.ReturnParameter.GetCustomAttribute<TupleElementNamesAttribute>();
        Console.WriteLine($"[TupleElementNames] en RangoVelocidades: {string.Join(", ", nombres?.TransformNames ?? [])}");

        // c) Consecuencia práctica: al serializar a JSON los nombres se pierden.
        Console.WriteLine($"JSON por defecto:       {JsonSerializer.Serialize(rango)}");   // {} : solo serializa propiedades
        Console.WriteLine($"JSON con IncludeFields: {JsonSerializer.Serialize(rango, OpcionesConCampos)}");   // Item1/Item2
        // Para datos que salen del programa (APIs, ficheros, logs): un record con nombre (lección 10).
    }

    private static readonly JsonSerializerOptions OpcionesConCampos = new() { IncludeFields = true };
}

// ============================================================================
// Laboratorio de errores (lección 21)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS8124: una tupla necesita al menos dos elementos ---
// internal static class LabTuplas1
// {
//     public static (int Solo) Uno() => 1;
// }

// --- 2 · CS0029: el número de elementos tiene que coincidir ---
// internal static class LabTuplas2
// {
//     public static (string, string) Probar() => ("Audi", "A3", 2008);
// }

// --- 3 · CS8132 (+ CS8130): deconstruir en más variables de las que tiene la tupla ---
// internal static class LabTuplas3
// {
//     public static void Probar() { var (a, b, c) = ("Audi", "A3"); }
// }

// --- 4 · CS8123 (aviso → error): el nombre de la tupla se ignora porque el destino usa otros ---
// internal static class LabTuplas4
// {
//     public static (decimal Minima, decimal Maxima) Probar() => (Min: 1m, Max: 2m);
// }
// Por qué: los nombres no forman parte del tipo; el compilador avisa porque suele ser un error de orden.

// --- 5 · CS1501 + CS8129: Vehiculo no tiene un Deconstruct de 4 elementos ---
// (CS1501: ninguna sobrecarga de Deconstruct tiene 4 parámetros; CS8129: no hay Deconstruct adecuado.)
// internal static class LabTuplas5
// {
//     public static void Probar(Moto moto) { var (a, b, c, d) = moto; }
// }
