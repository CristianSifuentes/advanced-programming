using System.Diagnostics;
using System.Dynamic;
using System.Reflection;
using System.Runtime.CompilerServices;
using AutoShop.Store;
using AutoShop.Store.Extensions;
using Microsoft.CSharp.RuntimeBinder;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 14 del curso · Tipo dynamic
// https://www.netmentor.es/entrada/dynamic-type-csharp
//
//   var      → el COMPILADOR deduce el tipo y lo comprueba todo. Es solo una forma corta de escribirlo.
//   object   → tipo estático object: solo puedes usar lo que tiene object (ToString, Equals...).
//   dynamic  → tipo estático object + "no compruebes nada": cada uso se resuelve AL EJECUTAR.
//
// Ya apareció en la lección 10 (Reportes.MarcaDesdeDinamico) como antiejemplo. Aquí se ve por dentro.
// ============================================================================
public static class Leccion14Dynamic
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 14 · dynamic ===");

        Paso1QueEsPorDentro();
        Paso2SobrecargaEnEjecucion();
        Paso3Riesgos();
        Paso4UsoLegitimo();
        Paso5Coste();
    }

    // Paso 1: dynamic NO es un tipo nuevo. Es object con una marca para el compilador.
    private static void Paso1QueEsPorDentro()
    {
        Console.WriteLine("\n--- Paso 1: qué es dynamic por dentro ---");

        dynamic variable = 1;
        Console.WriteLine($"variable = 1      → el objeto es {variable.GetType().Name}");
        variable = "Ducati";
        Console.WriteLine($"variable = texto  → el objeto es {variable.GetType().Name}");
        // Matiz al artículo: lo que cambia es el tipo del OBJETO al que apunta. El tipo de la VARIABLE
        // sigue siendo el mismo (object). Con 'object variable' pasaría exactamente lo mismo con GetType().

        // En los metadatos un parámetro dynamic es object con el atributo [Dynamic].
        ParameterInfo parametro = typeof(Reportes).GetMethod(nameof(Reportes.MarcaDesdeDinamico))!.GetParameters()[0];
        Console.WriteLine($"Reportes.MarcaDesdeDinamico(dynamic dato) → tipo real: {parametro.ParameterType.Name}, " +
                          $"[Dynamic]: {parametro.IsDefined(typeof(DynamicAttribute))}");
        // Por eso no se puede sobrecargar M(object) y M(dynamic): para el CLR son la misma firma (CS0111).
    }

    // Paso 2: con dynamic, la SOBRECARGA se decide al ejecutar, con el tipo REAL del objeto.
    // Es justo lo contrario de lo que vimos en la lección 6 (Test.Revisar).
    private static void Paso2SobrecargaEnEjecucion()
    {
        Console.WriteLine("\n--- Paso 2: sobrecarga resuelta al ejecutar ---");
        Test test = new();
        Moto moto = new("Ducati", "Scrambler", 190m, 2, 73m, "Gasolina", 803);

        Vehiculo comoVehiculo = moto;
        test.Revisar(comoVehiculo);   // estático: tipo de la VARIABLE (Vehiculo) → Revisar(Vehiculo)

        dynamic comoDynamic = comoVehiculo;
        test.Revisar(comoDynamic);    // dinámico: tipo del OBJETO (Moto) → Revisar(Moto)

        // Esto se llama "despacho múltiple" (multiple dispatch): elegir el método según el tipo real
        // de los ARGUMENTOS, no solo del objeto. virtual/override solo lo hace con 'this'.
        // Es el único caso en que dynamic aporta algo difícil de conseguir de otra forma
        // (sin dynamic, se resuelve con el patrón Visitor o con un switch de tipos).
    }

    // Paso 3: lo que el compilador ya no comprueba, falla al ejecutar.
    private static void Paso3Riesgos()
    {
        Console.WriteLine("\n--- Paso 3: riesgos ---");
        dynamic coche = new Coche("Toyota", "GR86", 226m, 4, 234m, "Gasolina", "Trasera");

        // a) Un nombre mal escrito compila (el ejemplo del artículo: variableTest.Valor).
        Intentar("coche.Marka", () => coche.Marka);

        // b) Los métodos de extensión NO funcionan con dynamic: el binder no conoce los 'using'.
        Intentar("coche.VelocidadMaximaMph()", () => coche.VelocidadMaximaMph());
        // Solución: llamarlo como método estático → VehiculoExtensions.VelocidadMaximaMph(coche)
        Console.WriteLine($"  VehiculoExtensions.VelocidadMaximaMph(coche) → {VehiculoExtensions.VelocidadMaximaMph(coche)}");

        // c) Lo que no es público tampoco: el binder respeta la accesibilidad (DetalleEspecifico es protected).
        Intentar("coche.DetalleEspecifico()", () => coche.DetalleEspecifico());

        // d) dynamic "contagia": el resultado de una operación dynamic también es dynamic.
        #pragma warning disable IDE0008 // Avanzado 20: la lección enseña que var aquí es dynamic
        var marca = coche.Marca;   // 'var' aquí es dynamic, no string
        #pragma warning restore IDE0008
        Intentar("marca.ToUpperr()  (var marca = coche.Marca)", () => marca.ToUpperr());
        // ¿Por qué compila ToUpperr (mal escrito)? Porque 'marca' es dynamic: el contagio llega hasta aquí.
        // Por eso conviene "salir" de dynamic cuanto antes, escribiendo el tipo:
        string marcaTipada = coche.Marca;   // a partir de aquí, marcaTipada.ToUpperr() sería CS1061
        Console.WriteLine($"  string marcaTipada = coche.Marca → {marcaTipada.ToUpperInvariant()}");

        static void Intentar(string codigo, Func<object?> accion)
        {
            try
            {
                Console.WriteLine($"  {codigo} → {accion()}");
            }
            catch (RuntimeBinderException ex)
            {
                Console.WriteLine($"  {codigo} → RuntimeBinderException: {ex.Message}");
            }
        }
    }

    // Paso 4: un uso razonable. Datos cuya forma no se conoce al compilar.
    private static void Paso4UsoLegitimo()
    {
        Console.WriteLine("\n--- Paso 4: uso legítimo (datos sin forma fija) ---");

        // a) DynamicObject propio: AutoShop.Store/FichaFabricante.cs
        dynamic fichaDucati = new FichaFabricante("par=124;peso=195;asiento=830");
        dynamic fichaVolvo = new FichaFabricante("ejes=3;tara=9200;euro=6");
        decimal relacion = fichaDucati.Par / fichaDucati.Peso;   // salgo de dynamic al asignar a decimal
        Console.WriteLine($"Ducati: par/peso = {relacion:F3} Nm/kg · Volvo: tara {fichaVolvo.Tara} kg, Euro {fichaVolvo.Euro}");
        try
        {
            Console.WriteLine(fichaVolvo.Asiento);
        }
        catch (RuntimeBinderException)
        {
            Console.WriteLine("Volvo no trae 'asiento' → TryGetMember devolvió false → RuntimeBinderException");
        }

        // b) ExpandoObject: una "bolsa" de propiedades que se crean al asignarlas.
        dynamic pedido = new ExpandoObject();
        pedido.Cliente = "Taller Norte";
        pedido.Piezas = 3;
        pedido.Urgente = true;
        // Por dentro es un IDictionary<string, object?>: se puede recorrer.
        foreach (KeyValuePair<string, object?> campo in (IDictionary<string, object?>)pedido)
        {
            Console.WriteLine($"  pedido.{campo.Key} = {campo.Value}");
        }

        // Otros usos reales: interoperar con COM (Office), con lenguajes dinámicos (IronPython)
        // y el despacho múltiple del paso 2. Para JSON, hoy es mejor System.Text.Json (JsonNode
        // o clases tipadas) que dynamic.
    }

    // Paso 5: el coste. La primera llamada en cada sitio es muy cara; las siguientes usan caché.
    private static void Paso5Coste()
    {
        Console.WriteLine("\n--- Paso 5: coste ---");
        Moto moto = new("Honda", "Hornet", 210m, 2, 92m, "Gasolina", 755);
        dynamic motoDinamica = moto;
        const int veces = 1_000_000;

        Stopwatch reloj = Stopwatch.StartNew();
        decimal sumaTipada = 0;
        for (int i = 0; i < veces; i++)
        {
            sumaTipada += moto.VelocidadMaxima;
        }
        double tipada = reloj.Elapsed.TotalMilliseconds;

        reloj.Restart();
        decimal sumaDinamica = 0;
        for (int i = 0; i < veces; i++)
        {
            sumaDinamica += motoDinamica.VelocidadMaxima;
        }
        double dinamica = reloj.Elapsed.TotalMilliseconds;

        Console.WriteLine($"{veces:N0} lecturas → tipada: {tipada:F1} ms · dynamic: {dinamica:F1} ms (mismo total: {sumaTipada == sumaDinamica})");
        // Por debajo: cada uso de dynamic se compila como un "CallSite" con caché. La primera vez, el binder
        // analiza el tipo con reflexión y genera código; después, compara el tipo y reutiliza ese código.
        // Además el decimal vuelve en una caja (object) y hay que desempaquetarlo.
    }
}

// ============================================================================
// Laboratorio de errores (lección 14)
// Pocos errores de compilación: la gracia de dynamic es que el compilador NO comprueba.
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0111: M(object) y M(dynamic) son la misma firma ---
// internal static class LabDynamic1
// {
//     public static void Mostrar(object o) { }
//     public static void Mostrar(dynamic d) { }
// }

// --- 2 · CS1977: no se puede pasar una lambda a una llamada dinámica ---
// internal static class LabDynamic2
// {
//     public static void Probar(dynamic lista) { lista.Where(x => x != null); }
// }
// Por qué: una lambda no tiene tipo propio y al compilar no se sabe a qué delegado convertirla.

// --- 3 · CS1973: un método de extensión no se puede despachar dinámicamente ---
// internal static class LabDynamic3
// {
//     public static void Probar(List<Vehiculo> flota, dynamic cuantos) { _ = flota.Take(cuantos); }
// }
// Por qué: Take es una extensión (LINQ) y el binder de ejecución no ve los 'using'. Como el receptor
// (flota) SÍ tiene tipo, el compilador lo detecta ya. Si el receptor es dynamic (paso 3), compila y falla al ejecutar.
// Solución: dar tipo al argumento → flota.Take((int)cuantos)
