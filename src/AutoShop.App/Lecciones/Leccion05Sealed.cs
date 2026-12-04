using System.Reflection;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 5 del curso · Modificador sealed
// https://www.netmentor.es/entrada/sealed-csharp
//
// sealed en una CLASE: nadie puede heredar de ella.
// sealed en un override: las derivadas ya no pueden volver a sobrescribir ese miembro.
// (El artículo lo compara con 'final' de Java: es la misma idea.)
// ============================================================================
public static class Leccion05Sealed
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 5 · sealed ===");

        Paso1ClasesSelladas();
        Paso2MetodosSellados();
        Paso3SealedYPolimorfismo();
    }

    // Paso 1: qué clases del proyecto están cerradas, y por qué.
    private static void Paso1ClasesSelladas()
    {
        Console.WriteLine("\n--- Paso 1: clases selladas en AutoShop.Store ---");

        // Recorre los tipos públicos del ensamblado y clasifica cada clase.
        Type[] publicos = typeof(Vehiculo).Assembly.GetExportedTypes();
        IEnumerable<Type> clases = publicos
            .Where(t => t.IsClass && !t.IsNested)
            .OrderBy(t => t.Name);

        foreach (Type t in clases)
        {
            // Una clase static es, en IL, "abstract sealed": hay que mirarlo antes que IsSealed.
            string tipo = (t.IsAbstract, t.IsSealed) switch
            {
                (true, true) => "static (abstract + sealed en IL)",
                (true, false) => "abstract (hay que heredar)",
                (false, true) => "sealed (no se hereda)",
                (false, false) => "abierta",
            };
            Console.WriteLine($"  {t.Name,-22} {tipo}");
        }
        // Fíjate en ResumenVehiculo: un record también puede (y suele) ser sealed.

        // Sorpresa: sin el filtro !IsNested salen tipos con nombres como <G>$F7A4... y <M>$EC39...
        // Son clases que el compilador genera para el bloque 'extension' de C# 14 (lección 9):
        // <G>$… ("grouping", sealed) anidada en CamionExtensions, y <M>$… ("marker", static)
        // anidada a su vez dentro de <G>$…. Describen el receptor (Camion camion) en los metadatos.
        // No las escribiste tú, pero existen en el ensamblado igual que las tuyas.
        Type[] generados = publicos.Where(t => t.IsNested).ToArray();
        Console.WriteLine($"  (+{generados.Length} tipos anidados generados por el compilador: " +
                          $"{string.Join(", ", generados.Select(t => $"{t.DeclaringType?.Name}.{t.Name[..3]}…"))})");
    }

    // Paso 2: sealed override. El método sigue siendo virtual, pero es el último de la cadena.
    private static void Paso2MetodosSellados()
    {
        Console.WriteLine("\n--- Paso 2: sealed override ---");

        // a) Camion.Arrancar(): el ejemplo del artículo (allí era Moto.Acelerar()).
        MethodInfo arrancar = typeof(Camion).GetMethod(nameof(Camion.Arrancar))!;
        Console.WriteLine($"Camion.Arrancar → virtual: {arrancar.IsVirtual}, final (sealed): {arrancar.IsFinal}");
        // IsVirtual sigue siendo True: el método vive en la tabla de métodos virtuales (vtable) y una
        // variable VehiculoMotorizado llega a él. IsFinal = True es el 'sealed': en IL se marca "final".

        // b) Vehiculo.ToString(): sealed override en la BASE para fijar el formato a toda la jerarquía.
        MethodInfo toString = typeof(Moto).GetMethod(nameof(ToString), Type.EmptyTypes)!;
        Console.WriteLine($"Moto.ToString lo declara: {toString.DeclaringType?.Name}, final: {toString.IsFinal}");

        Moto moto = new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);
        Console.WriteLine(moto);   // Console.WriteLine(object) llama a ToString() → el de Vehiculo
    }

    // Paso 3: sellar no apaga el polimorfismo.
    private static void Paso3SealedYPolimorfismo()
    {
        Console.WriteLine("\n--- Paso 3: sealed y polimorfismo ---");

        // Coche y Triciclo son sealed, pero se usan a través de la base y de la interfaz igual que antes.
        List<object> objetos = new()
        {
            new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"),
            new Triciclo("Piaggio", "Ape", 60m, 9m, "Gasolina", "Moto"),
        };

        foreach (object o in objetos)
        {
            Console.WriteLine(o.ToString());              // object → Vehiculo.ToString (sealed override)
            if (o is IInspeccionable inspeccionable)
            {
                inspeccionable.Inspeccionar();            // interfaz → implementación de la clase sellada
            }
        }

        // Lo que SÍ cambia por debajo (ver docs/bajo-nivel/05-sealed.pdf):
        // - Con una variable de tipo Coche, el JIT sabe que no hay derivadas: puede llamar a
        //   Coche.Acelerar() directamente (sin buscar en la vtable) e incluso hacer inline.
        //   Se llama "desvirtualización".
        // - 'o is Coche' en una clase sellada es comparar un puntero (el tipo exacto); en una abierta
        //   hay que recorrer la cadena de clases base.
        // Por eso .NET recomienda sellar las clases que no se diseñan para heredar (analizador CA1852).
    }
}

// ============================================================================
// Laboratorio de errores (lección 5)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0509: no se puede heredar de una clase sealed (el Furgoneta : Coche del artículo) ---
// internal sealed class Furgoneta : Coche { }

// --- 2 · CS0509 también para un tipo sellado ahora: Triciclo ---
// internal sealed class TricicloCarga : Triciclo
// {
//     public TricicloCarga() : base("Piaggio", "Ape", 60m, 9m, "Gasolina", "Moto") { }
// }

// --- 3 · CS0239: no se puede sobrescribir un miembro sealed override ---
// internal sealed class MotoCustom : Moto
// {
//     public MotoCustom() : base("Harley", "Iron", 180m, 2, 65m, "Gasolina", 883) { }
//     public override string ToString() => "otra cosa";   // Vehiculo.ToString() es sealed override
// }
// Solución: sobrescribir DetalleEspecifico(), que es el punto de extensión pensado para eso.

// --- 4 · CS0238: sealed solo vale junto a override ---
// internal class Grua
// {
//     public sealed void Remolcar() { }
// }
// Por qué: un método que no es virtual ya no se puede sobrescribir; sellarlo no significa nada.

// --- 5 · CS0549: miembro virtual nuevo en una clase sellada ---
// internal sealed class Grua
// {
//     public virtual void Remolcar() { }
// }
// Por qué: virtual invita a sobrescribir, pero sealed prohíbe derivar. Nadie podría hacerlo.

// --- 6 · CS0628: miembro protected nuevo en una clase sellada (aviso → error por TreatWarningsAsErrors) ---
// internal sealed class Grua
// {
//     protected void Enganchar() { }
// }
// Por qué: protected significa "para mis derivadas", y una clase sellada no tiene. Usa private.
