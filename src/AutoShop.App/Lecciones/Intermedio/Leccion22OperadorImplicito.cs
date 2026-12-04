using System.Reflection;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 22 del curso · Operador implícito (implicit / explicit)
// https://www.netmentor.es/entrada/operador-implicito
//
//   public static implicit operator Destino(Origen o) { ... }   → conversión automática
//   public static explicit operator Destino(Origen o) { ... }   → hace falta un cast: (Destino)o
//
// Un operador de conversión es un MÉTODO ESTÁTICO que el compilador llama por ti.
// Matiz al artículo: no es que "se configure en tiempo de compilación" en vez de llamarse: SÍ se llama
// en cada conversión; lo que hace el compilador es ESCRIBIR esa llamada (op_Implicit) donde convierte.
//
// En el proyecto:
//   Resultado<T>  ← T                implicit  (el ejemplo del artículo)  · Garaje.Aparcar hace 'return vehiculo;'
//   Matricula     → string           implicit  (nunca falla)
//   Matricula     ← string           explicit  (puede fallar: FormatException)
// ============================================================================
public static class Leccion22OperadorImplicito
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 22 · Operador implícito ===");

        Paso1ElEjemploDelArticulo();
        Paso2ImplicitFrenteAExplicit();
        Paso3QueHayPorDebajo();
        Paso4Limites();
    }

    // Paso 1: T → Resultado<T> sin escribir Ok(...).
    private static void Paso1ElEjemploDelArticulo()
    {
        Console.WriteLine("\n--- Paso 1: el ejemplo del artículo (Resultado<T>) ---");

        Resultado<decimal> precio = 18999.90m;          // equivale a Resultado<decimal>.Ok(18999.90m)
        Console.WriteLine($"Resultado<decimal> precio = 18999.90m → {precio}");

        Resultado<int> plazas = PlazasLibres(3);
        Console.WriteLine($"PlazasLibres(3) → {plazas} · PlazasLibres(0) → {PlazasLibres(0)}");

        // Una conversión ESTÁNDAR puede ir antes de la definida por el usuario: int → decimal → Resultado<decimal>.
        Resultado<decimal> deEntero = 5;
        Console.WriteLine($"Resultado<decimal> deEntero = 5 → {deEntero} (int → decimal → Resultado)");

        Garaje<Moto> garaje = new("Motos", 1);
        Console.WriteLine($"Garaje.Aparcar (devuelve 'vehiculo' a secas) → {garaje.Aparcar(new Moto("Vespa", "GTS", 125m, 2, 23m, "Gasolina", 278)).Exito}");

        // El caso de uso más común: un método que devuelve el valor normal o un error.
        static Resultado<int> PlazasLibres(int libres) =>
            libres > 0 ? libres : Resultado<int>.Error("Parking completo");
        // ↑ ternario con tipo de destino (lección 13): la rama 'libres' (int) se convierte a Resultado<int>.
    }

    // Paso 2: cuándo implicit y cuándo explicit.
    private static void Paso2ImplicitFrenteAExplicit()
    {
        Console.WriteLine("\n--- Paso 2: implicit frente a explicit (Matricula) ---");

        // string → Matricula: EXPLÍCITO. El cast avisa al lector: "esto puede fallar".
        Matricula matricula = (Matricula)"4821-fgh";
        Console.WriteLine($"(Matricula)\"4821-fgh\" → {matricula}");

        try
        {
            Matricula mala = (Matricula)"hola";
            Console.WriteLine(mala);
        }
        catch (FormatException ex)
        {
            Console.WriteLine($"(Matricula)\"hola\" → FormatException: {ex.Message}");
        }

        // Para entradas de usuario, mejor TryParse: sin excepciones (patrón Try, lección 12).
        Console.WriteLine(Matricula.TryParse("7310 KLM", null, out Matricula otra)
            ? $"TryParse(\"7310 KLM\") → {otra}"
            : "inválida");

        // Matricula → string: IMPLÍCITO. Se usa donde se espera un string sin hacer nada.
        string texto = matricula;
        Console.WriteLine($"string texto = matricula → \"{texto}\" · Length = {texto.Length}");
        Console.WriteLine($"Patrones.EsMatricula(matricula) → {Patrones.EsMatricula(matricula)}");   // el método pide string

        // Igualdad por valor (record struct): dos Matricula con el mismo texto son iguales.
        Console.WriteLine($"(Matricula)\"4821FGH\" == (Matricula)\"4821-fgh\" → {(Matricula)"4821FGH" == matricula}");

        // La regla de .NET: implicit solo si NUNCA lanza y NO pierde información.
        // Lo mismo que los números: long l = 5;  (implícito)  ·  int i = (int)l;  (explícito, puede desbordar)
        long grande = 5_000_000_000;
        Console.WriteLine($"(int)5000000000 → {unchecked((int)grande)} (¡se pierde información! por eso es explícito)");
    }

    // Paso 3: por dentro, un operador es un método estático con nombre especial.
    private static void Paso3QueHayPorDebajo()
    {
        Console.WriteLine("\n--- Paso 3: por dentro ---");
        foreach (MethodInfo m in typeof(Matricula).GetMethods(BindingFlags.Public | BindingFlags.Static)
                     .Where(m => m.IsSpecialName && m.Name.StartsWith("op_", StringComparison.Ordinal)))
        {
            Console.WriteLine($"  {m.Name}({m.GetParameters()[0].ParameterType.Name}) → {m.ReturnType.Name}");
        }
        // 'string t = matricula;' se compila como 'string t = Matricula.op_Implicit(matricula);'.
        // op_Equality/op_Inequality son el == y != que genera el record struct.
    }

    // Paso 4: límites y precauciones.
    private static void Paso4Limites()
    {
        Console.WriteLine("\n--- Paso 4: límites ---");

        // a) Con interfaces no funciona: Resultado<IInspeccionable> r = algoInspeccionable;  → CS0029 (laboratorio, caso 2).
        Moto moto = new("Honda", "PCX", 110m, 2, 12m, "Gasolina", 125);
        Resultado<IInspeccionable> conInterfaz = Resultado<IInspeccionable>.Ok(moto);   // hay que ser explícito
        Console.WriteLine($"Resultado<IInspeccionable> con Ok(...): {conInterfaz.Exito}");

        // b) Un struct siempre tiene un valor "por defecto" que se salta el constructor y la validación.
        Matricula vacia = default;
        Console.WriteLine($"default(Matricula) → {vacia} · Valor es null: {vacia.Valor is null}");

        // c) Las conversiones implícitas son INVISIBLES al leer. Úsalas con tipos pequeños y obvios
        //    (Resultado<T>, unidades, identificadores). Si la conversión hace trabajo o puede sorprender,
        //    mejor un método con nombre: matricula.ToString(), Matricula.Parse(...).
    }
}

// ============================================================================
// Laboratorio de errores (lección 22)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0266: string → Matricula es explicit: falta el cast ---
// internal static class LabImplicito1
// {
//     public static Matricula Probar() => "1234 BCD";
// }
// Solución: (Matricula)"1234 BCD"  o  Matricula.Parse("1234 BCD")

// --- 2 · CS0029: no hay conversiones definidas por el usuario desde una interfaz ---
// internal static class LabImplicito2
// {
//     public static Resultado<IInspeccionable> Probar(IInspeccionable i) => i;
// }
// Por qué: una interfaz ya puede "ser" el destino por herencia; C# no deja que una conversión propia lo oculte.

// --- 3 · CS0556: la conversión tiene que ser desde o hacia el tipo que la declara ---
// internal sealed class LabImplicito3
// {
//     public static implicit operator string(int numero) => numero.ToString();
// }

// --- 4 · CS0557: no puede haber implicit y explicit para el mismo par de tipos ---
// internal readonly struct Kmh
// {
//     public static implicit operator decimal(Kmh k) => 0m;
//     public static explicit operator decimal(Kmh k) => 0m;
// }

// --- 5 · CS0558: un operador debe ser public y static ---
// internal readonly struct Mph
// {
//     private static implicit operator decimal(Mph m) => 0m;
// }

// --- 6 · CS0552: no se puede declarar una conversión hacia o desde una interfaz ---
// internal readonly struct Ficha
// {
//     public static implicit operator IInspeccionable(Ficha f) => null!;
// }
