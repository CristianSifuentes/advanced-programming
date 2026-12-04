using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 15 del curso · Generics
// https://www.netmentor.es/entrada/generics-csharp
//
// Un genérico es código con un HUECO para un tipo (T) que se rellena al usarlo.
// Se escribe una vez y el compilador lo comprueba para cada tipo concreto.
//
// En el proyecto:
//   Resultado<T>                         clase genérica (el OperationResult<T> del artículo)
//   Garaje<TVehiculo> where ... : VehiculoMotorizado    clase genérica con restricción
//   IGarajeLectura<out TVehiculo>        interfaz genérica covariante
//   Validar.MayorQueCero<T> where T : INumber<T>       método genérico en clase no genérica
//   Garaje<T>.Listar<TResultado>         método genérico dentro de una clase genérica
// ============================================================================
public static class Leccion15Generics
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 15 · Generics ===");

        Paso1ClaseGenerica();
        Paso2Restricciones();
        Paso3MetodosGenericos();
        Paso4PorDentro();
        Paso5Varianza();
    }

    // Paso 1: Resultado<T>. Un solo tipo, válido para cualquier valor.
    private static void Paso1ClaseGenerica()
    {
        Console.WriteLine("\n--- Paso 1: clase genérica Resultado<T> ---");

        Resultado<decimal> precio = Resultado<decimal>.Ok(18999.90m);
        Resultado<string> matricula = Resultado<string>.Error("Formato de matrícula inválido", "Falta la letra final");
        Console.WriteLine($"Resultado<decimal>: {precio}");
        Console.WriteLine($"Resultado<string>:  {matricula}");

        // Valor es T?: si no hubo éxito no hay valor. El compilador obliga a comprobarlo.
        if (precio.Exito)
        {
            decimal conIva = precio.Valor * 1.21m;   // sin cast: Valor ya es decimal
            Console.WriteLine($"Con IVA: {conIva:F2}");
        }
    }

    // Paso 2: restricciones. Qué tipos se admiten y qué se puede hacer con T dentro.
    private static void Paso2Restricciones()
    {
        Console.WriteLine("\n--- Paso 2: Garaje<TVehiculo> con restricción ---");
        Garaje<Moto> garajeMotos = new("Garaje motos", capacidad: 2);

        Moto ducati = new("Ducati", "Diavel", 270m, 2, 168m, "Gasolina", 1158);
        Moto honda = new("Honda", "Africa Twin", 200m, 2, 101m, "Gasolina", 1084);
        Moto ktm = new("KTM", "390 Adventure", 170m, 2, 44m, "Gasolina", 373);

        honda.Arrancar();
        Console.WriteLine(garajeMotos.Aparcar(ducati));   // Ok
        Console.WriteLine(garajeMotos.Aparcar(honda));    // Error: motor encendido (usa un miembro de VehiculoMotorizado)
        honda.Apagar();
        Console.WriteLine(garajeMotos.Aparcar(honda));    // Ok
        Console.WriteLine(garajeMotos.Aparcar(ktm));      // Error: lleno

        // El indexador devuelve Moto, no VehiculoMotorizado: se puede usar Cilindrada sin cast.
        Console.WriteLine($"Plaza 0: {garajeMotos[0].Marca}, {garajeMotos[0].Cilindrada} cc");

        // garajeMotos.Aparcar(new Coche());     // ❌ CS1503: un Garaje<Moto> no admite un Coche
        // Garaje<string> raro = new("x", 1);    // ❌ CS0311: string no hereda de VehiculoMotorizado

        // Un garaje "de todo" sigue siendo posible eligiendo la base como T:
        Garaje<VehiculoMotorizado> mixto = new("Garaje mixto", 5);
        mixto.Aparcar(ktm);
        mixto.Aparcar(new Coche("Kia", "EV6", 185m, 4, 229m, "Eléctrico", "Total"));
        mixto.ArrancarTodos();
    }

    // Paso 3: métodos genéricos. El tipo se deduce de los argumentos.
    private static void Paso3MetodosGenericos()
    {
        Console.WriteLine("\n--- Paso 3: métodos genéricos ---");

        // a) Validar.MayorQueCero<T> con INumber<T>: el mismo método para int y para decimal.
        int ejes = Validar.MayorQueCero(3, "ejes");              // T = int (deducido)
        decimal potencia = Validar.MayorQueCero(150.5m, "kW");   // T = decimal
        double peso = Validar.MayorQueCero<double>(1.2, "t");    // T explícito
        Console.WriteLine($"Validados: {ejes} ejes, {potencia} kW, {peso} t");
        try
        {
            _ = new Moto("Rieju", "MRT", 45m, 2, 3m, "Gasolina", 0);   // Cilindrada 0 → T = int
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"Moto con 0 cc → {ex.ParamName}: rechazada por el mismo método genérico");
        }

        // b) Método genérico en una clase genérica: TResultado lo deduce la lambda.
        Garaje<Camion> naves = new("Naves", 3);
        naves.Aparcar(new Camion("Scania", "R450", 110m, 450m, "Diésel", 24000m, 3));
        naves.Aparcar(new Camion("DAF", "XF", 110m, 530m, "Diésel", 26000m, 4));
        List<decimal> capacidades = naves.Listar(c => c.CapacidadCarga);   // TResultado = decimal
        List<string> nombres = naves.Listar(c => $"{c.Marca} {c.Modelo}"); // TResultado = string
        Console.WriteLine($"Capacidades: {string.Join(", ", capacidades)} · {string.Join(", ", nombres)}");

        // c) Un método genérico propio, con dos restricciones a la vez.
        Coche enBlanco = CrearEnBlanco<Coche>();
        Console.WriteLine($"CrearEnBlanco<Coche>(): {enBlanco.Tipo} con {enBlanco.NumeroRuedas} ruedas, marca '{enBlanco.Marca}'");
        // CrearEnBlanco<Moto>();     // ❌ CS0310: Moto no tiene constructor público sin parámetros
    }

    // where TVehiculo : Vehiculo, new()
    //   Vehiculo → dentro puedo usar Marca, Tipo...;  new() → puedo hacer 'new TVehiculo()'.
    //   El orden importa: la clase base (o class/struct) primero y new() siempre al final (CS0401).
    private static TVehiculo CrearEnBlanco<TVehiculo>()
        where TVehiculo : Vehiculo, new()
    {
        TVehiculo vehiculo = new();   // sin la restricción new(): CS0304
        Console.WriteLine($"  CrearEnBlanco<{typeof(TVehiculo).Name}>: Tipo = {vehiculo.Tipo}");
        return vehiculo;
    }

    // Paso 4: los genéricos existen de verdad al ejecutar ("reificación"), no solo al compilar.
    private static void Paso4PorDentro()
    {
        Console.WriteLine("\n--- Paso 4: genéricos por dentro ---");

        // a) Cada combinación es un tipo distinto en ejecución (en Java no: allí se "borran").
        Console.WriteLine($"Garaje<Moto> == Garaje<Coche>: {typeof(Garaje<Moto>) == typeof(Garaje<Coche>)}");
        // El nombre en IL lleva `1 = "número de parámetros de tipo" (Dictionary`2, Func`3...).
        Console.WriteLine($"Nombre real: {typeof(Garaje<Moto>).Name}, argumento: {typeof(Garaje<Moto>).GetGenericArguments()[0].Name}");
        Console.WriteLine($"Definición abierta: {typeof(Garaje<>).Name}, ¿genérica abierta?: {typeof(Garaje<>).ContainsGenericParameters}");

        // b) Por eso un campo static es distinto para cada T.
        Console.WriteLine($"Resultado<Moto>.Creados = {Resultado<Moto>.Creados}, Resultado<Camion>.Creados = {Resultado<Camion>.Creados}, " +
                          $"Resultado<decimal>.Creados = {Resultado<decimal>.Creados}");

        // c) Código máquina: para T de VALOR (int, decimal) el JIT genera una copia especializada
        //    (sin boxing). Para T de REFERENCIA comparte una sola versión (todas las referencias
        //    miden lo mismo) usando un marcador interno llamado __Canon.
    }

    // Paso 5: varianza. ¿Un garaje de motos "es" un garaje de vehículos?
    private static void Paso5Varianza()
    {
        Console.WriteLine("\n--- Paso 5: covarianza (out T) ---");
        Garaje<Moto> motos = new("Motos", 3);
        motos.Aparcar(new Moto("Vespa", "GTS", 125m, 2, 23m, "Gasolina", 278));

        // Como clase, NO: si Garaje<Moto> fuera un Garaje<VehiculoMotorizado>, se podría aparcar un Camion.
        // Garaje<VehiculoMotorizado> todos = motos;   // ❌ CS0029

        // A través de la interfaz de solo lectura (out TVehiculo), SÍ: de ella solo salen motos.
        IGarajeLectura<VehiculoMotorizado> lectura = motos;
        Console.WriteLine($"Leído como IGarajeLectura<VehiculoMotorizado>: {lectura[0].Marca} ({lectura.Ocupadas} plaza)");

        // Lo mismo que hace .NET con IEnumerable<out T>:
        IEnumerable<Vehiculo> comoVehiculos = motos.Vehiculos;
        Console.WriteLine($"IEnumerable<Moto> → IEnumerable<Vehiculo>: {comoVehiculos.Count()} elemento");
        // List<Vehiculo> lista = new List<Moto>();    // ❌ CS0029: List<T> no es covariante (tiene Add)
    }
}

// ============================================================================
// Laboratorio de errores (lección 15)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0311: el tipo no cumple la restricción de clase base ---
// internal static class LabGenerics1 { public static Garaje<string>? Probar() => null; }

// --- 2 · CS0019: sin restricción, T no tiene operadores ---
// internal static class LabGenerics2
// {
//     public static bool Mayor<T>(T a, T b) => a > b;
// }
// Solución: where T : INumber<T> (como Validar.MayorQueCero) o where T : IComparable<T> y a.CompareTo(b) > 0

// --- 3 · CS0304: 'new T()' sin la restricción new() ---
// internal static class LabGenerics3
// {
//     public static T Crear<T>() => new T();
// }

// --- 4 · CS0310: el tipo no tiene constructor público sin parámetros ---
// internal static class LabGenerics4
// {
//     public static T Crear<T>() where T : new() => new T();
//     public static Moto Probar() => Crear<Moto>();
// }
// Por qué: Moto solo tiene un constructor con 7 parámetros. Coche sí tiene Coche() (paso 3c).

// --- 5 · CS0453: where T : struct no admite tipos de referencia ---
// internal static class LabGenerics5
// {
//     public static T? Vacio<T>() where T : struct => null;
//     public static void Probar() => Vacio<string>();
// }

// --- 6 · CS0452: where T : class no admite tipos de valor ---
// internal static class LabGenerics6
// {
//     public static T? Nada<T>() where T : class => null;
//     public static void Probar() => Nada<int>();
// }

// --- 7 · CS0401: new() tiene que ser la ÚLTIMA restricción ---
// internal static class LabGenerics7
// {
//     public static T Crear<T>() where T : new(), Vehiculo => new T();
// }

// --- 8 · CS1961: varianza inválida: un T 'out' no puede usarse como parámetro de entrada ---
// internal interface IGarajeEscritura<out T>
// {
//     void Aparcar(T vehiculo);
// }
// Por qué: si se pudiera, un IGarajeEscritura<Moto> usado como <Vehiculo> aceptaría un Camion.
// Solución: para lo que solo ENTRA se usa 'in' (contravarianza), como en Action<in T>.
