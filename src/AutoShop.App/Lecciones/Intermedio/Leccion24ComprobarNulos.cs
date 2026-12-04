using System.Diagnostics.CodeAnalysis;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 24 del curso · Comprobar valores nulos
// https://www.netmentor.es/entrada/comprobar-valores-nulos
//
//   C# 6 y antes   x == null / x != null     ← llama a operator == si el tipo lo sobrescribe
//   C# 7           x is null                 ← NUNCA llama a ningún operador
//                  x ?? valor, x ?? throw ...
//   C# 8           x is { }                  ← "no es null" (patrón de propiedades vacío)
//   C# 9           x is not null             ← la forma clara
//
// En el proyecto:
//   Cliente                          == sobrescrito bien hecho (usa 'is null' por dentro)
//   VehiculoMotorizado.Propietario   referencia que PUEDE ser null (Cliente?)
//   ServicioInspeccion (constructor) ArgumentNullException.ThrowIfNull
//   RepositorioVehiculosExtensions   TryBuscar con [NotNullWhen(true)]
//
// Correcciones al artículo:
//   - 'int i = null;' no compila (CS0037): int no admite null. Haría falta int? (lección 11).
//   - La propuesta 'parametro!!' llegó a la preview de C# 11 y se RETIRÓ. Lo que quedó es
//     ArgumentNullException.ThrowIfNull(parametro) (.NET 6), que hace lo mismo en una línea.
//   - 'is object' y 'is { }' no son iguales en todo: con un int? 'is { }' mira HasValue sin caja.
// ============================================================================
public static class Leccion24ComprobarNulos
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 24 · Comprobar nulos ===");

        Paso1LasFormas();
        Paso2OperadorSobrescrito();
        Paso3ValidarArgumentos();
        Paso4AnalisisDeFlujo();
        Paso5Genericos();
    }

    // Paso 1: todas las formas del artículo, sobre la misma referencia que puede ser null.
    private static void Paso1LasFormas()
    {
        Console.WriteLine("\n--- Paso 1: las formas de comprobar null ---");
        Coche exposicion = new("Mazda", "MX-5", 220m, 4, 184m, "Gasolina", "Trasera");
        Coche vendido = new("Mazda", "CX-30", 200m, 4, 186m, "Gasolina", "Delantera")
        {
            Propietario = new Cliente("12345678z", "Lucía Pardo", "lucia@example.com"),
        };

        foreach (Coche coche in new[] { exposicion, vendido })
        {
            Cliente? p = coche.Propietario;
            Console.WriteLine($"{coche.Modelo,-6}: == null {p == null,-5} · is null {p is null,-5} · " +
                              $"is not null {p is not null,-5} · is {{ }} {p is { },-5} · is object {p is object,-5} · !(is null) {!(p is null)}");
        }

        // ?. y ?? juntos: "si hay propietario, su nombre; si no, un texto".
        Console.WriteLine($"Dueño del MX-5: {exposicion.Propietario?.Nombre ?? "(en exposición)"}");

        // El patrón de propiedades comprueba null Y extrae a la vez: 'email' solo existe si nada es null.
        if (vendido is { Propietario.Email: { } email })
        {
            Console.WriteLine($"Avisar al dueño del CX-30 en {email}");
        }
        // Equivale a: vendido is not null && vendido.Propietario is not null && vendido.Propietario.Email is not null
    }

    // Paso 2: por qué 'is null' es más seguro que '== null'.
    private static void Paso2OperadorSobrescrito()
    {
        Console.WriteLine("\n--- Paso 2: cuando == está sobrescrito ---");

        // a) El ejemplo del artículo: un == que siempre devuelve true.
        SiempreIgual? nada = null;
        Console.WriteLine($"SiempreIgual: nada != null → {nada != null} (¡mentira!) · nada is not null → {nada is not null}");

        // b) Más realista: un == que compara campos SIN pensar en null. 'x == null' entra en el operador
        //    y desreferencia null. 'x is null' no entra en ningún operador.
        ClienteDescuidado? sinDueno = null;
        // Con Nullable activado el compilador YA avisa (CS8604/CS8625): el operador declara parámetros
        // sin '?' y se le está pasando null. Se silencia solo para ver qué pasaría sin Nullable.
        try
        {
#pragma warning disable CS8604, CS8625
            Console.WriteLine(sinDueno == null);
#pragma warning restore CS8604, CS8625
        }
        catch (NullReferenceException)
        {
            Console.WriteLine("ClienteDescuidado: sinDueno == null → NullReferenceException (dentro del operator ==)");
        }
        Console.WriteLine($"ClienteDescuidado: sinDueno is null → {sinDueno is null}");

        // c) Bien hecho (AutoShop.Store/Cliente.cs): igualdad por NIF y null controlado en los dos lados.
        Cliente a = new("12345678Z", "Lucía Pardo");
        Cliente b = new(" 12345678z ", "Lucía P.");
        Cliente? ninguno = null;
        Console.WriteLine($"Cliente: a == b {a == b} (mismo NIF) · ReferenceEquals(a, b) {ReferenceEquals(a, b)} · a == null {a == ninguno} · null == null {ninguno == null}");

        // Por dentro: '==' con un operador sobrescrito es una LLAMADA a op_Equality.
        // 'is null' se compila como una comparación directa de la referencia con null (ldnull + ceq).
        Console.WriteLine($"Cliente tiene op_Equality: {typeof(Cliente).GetMethod("op_Equality") is not null}");
    }

    // Paso 3: comprobar null en los PARÁMETROS de entrada.
    private static void Paso3ValidarArgumentos()
    {
        Console.WriteLine("\n--- Paso 3: validar argumentos ---");

        // ServicioInspeccion valida sus dependencias en el constructor. Con 'null!' se "engaña" al
        // compilador (el ! dice "confía en mí, no es null"), y el ThrowIfNull lo para en la puerta.
        try
        {
            _ = new ServicioInspeccion(null!, new NotificadorConsola(), TimeProvider.System);
        }
        catch (ArgumentNullException ex)
        {
            Console.WriteLine($"ThrowIfNull → ArgumentNullException, ParamName = '{ex.ParamName}'");
        }

        try
        {
            _ = new Cliente("   ", "Sin NIF");
        }
        catch (ArgumentException ex) when (ex is not ArgumentNullException)
        {
            Console.WriteLine($"ThrowIfNullOrWhiteSpace(\"   \") → ArgumentException, ParamName = '{ex.ParamName}'");
        }

        // Lo que hacía falta antes de ThrowIfNull (y lo que el artículo dice que genera Rider):
        //   if (repositorio == null) throw new ArgumentNullException(nameof(repositorio));
        // ThrowIfNull recibe el NOMBRE solo gracias a [CallerArgumentExpression("argument")].
    }

    // Paso 4: Nullable activado (<Nullable>enable</Nullable> en Directory.Build.props).
    // El compilador sigue cada variable y sabe en qué punto puede ser null.
    private static void Paso4AnalisisDeFlujo()
    {
        Console.WriteLine("\n--- Paso 4: el compilador sigue los null ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("2468 BCD", new Moto("Yamaha", "MT-07", 214m, 2, 73m, "Gasolina", 689));

        // Buscar devuelve VehiculoMotorizado?: sin comprobar, 'encontrado.Marca' sería CS8602.
        VehiculoMotorizado? encontrado = repositorio.Buscar("2468 BCD");
        if (encontrado is not null)
        {
            Console.WriteLine($"Buscar + is not null: {encontrado.Marca}");   // aquí ya es "no null"
        }

        // TryBuscar con [NotNullWhen(true)]: dentro del if, 'moto' es no-null sin más comprobaciones.
        if (repositorio.TryBuscar("2468 BCD", out VehiculoMotorizado? moto))
        {
            Console.WriteLine($"TryBuscar: {moto.Marca} {moto.Modelo}");
        }
        Console.WriteLine($"TryBuscar(\"0000 XXX\") → {repositorio.TryBuscar("0000 XXX", out _)}");

        // El análisis de flujo es SOLO del compilador. En ejecución, un 'string' puede seguir siendo null.
        string engaño = null!;
        Console.WriteLine($"string engaño = null!; → compila, y engaño is null = {engaño is null}");

        // [MemberNotNull], [NotNull], [MaybeNullWhen], [DoesNotReturn]... son más atributos para lo mismo:
        // explicar al compilador lo que un método garantiza sobre los null.
        Console.WriteLine($"EsMatriculaValida(null) → {EsMatriculaValida(null)}");
    }

    private static bool EsMatriculaValida([NotNullWhen(true)] string? texto) =>
        texto is not null && Patrones.EsMatricula(texto);

    // Paso 5: con genéricos, 'is null' funciona para CUALQUIER T.
    private static void Paso5Genericos()
    {
        Console.WriteLine("\n--- Paso 5: null y genéricos ---");
        Console.WriteLine($"EsNulo<string>(null) {EsNulo<string?>(null)} · EsNulo<int>(0) {EsNulo(0)} · " +
                          $"EsNulo<int?>(null) {EsNulo<int?>(null)} · EsNulo<Neumatico>(default) {EsNulo(default(Neumatico))}");
        // Para un T de valor (int, Neumatico) 'is null' es siempre false y el JIT lo elimina.
        // Para int? mira HasValue. Ojo: 'default' no es lo mismo que null: default(int) es 0.
        Console.WriteLine($"EsDefault(0) {EsDefault(0)} · EsDefault(\"\") {EsDefault("")} · EsDefault<string?>(null) {EsDefault<string?>(null)}");

        static bool EsNulo<T>(T valor) => valor is null;
        static bool EsDefault<T>(T valor) => EqualityComparer<T>.Default.Equals(valor, default);
    }
}

// --- Tipos solo para la demostración ---

// El ejemplo del artículo: un == que no compara nada. CA1067/CS0660/CS0661 obligan a sobrescribir
// también Equals y GetHashCode; se hace "mal" a propósito solo en los operadores.
#pragma warning disable CA1065, CA1067
internal sealed class SiempreIgual
{
    public static bool operator ==(SiempreIgual? izquierda, SiempreIgual? derecha) => true;
    public static bool operator !=(SiempreIgual? izquierda, SiempreIgual? derecha) => true;
    public override bool Equals(object? obj) => true;
    public override int GetHashCode() => 0;
}

// Un == "normal" que olvida los null: la versión mala de Cliente.
internal sealed class ClienteDescuidado
{
    public string Nif { get; init; } = "";
    public static bool operator ==(ClienteDescuidado izquierda, ClienteDescuidado derecha) => izquierda.Nif == derecha.Nif;
    public static bool operator !=(ClienteDescuidado izquierda, ClienteDescuidado derecha) => !(izquierda == derecha);
    public override bool Equals(object? obj) => obj is ClienteDescuidado otro && Nif == otro.Nif;
    public override int GetHashCode() => Nif.GetHashCode(StringComparison.Ordinal);
}
#pragma warning restore CA1065, CA1067

// ============================================================================
// Laboratorio de errores (lección 24)
// Con <Nullable>enable</Nullable> y TreatWarningsAsErrors, los avisos de null son ERRORES aquí.
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0037: el ejemplo del artículo 'int i = null' no compila ---
// internal static class LabNulos1
// {
//     public static int? Probar() { int i = null; return i; }
// }
// Solución: int? i = null;

// --- 2 · CS8602: desreferenciar algo que puede ser null ---
// internal static class LabNulos2
// {
//     public static string Probar(Coche coche) => coche.Propietario.Nombre;
// }
// Solución: coche.Propietario?.Nombre ?? "(sin dueño)"  ·  if (coche.Propietario is { } p) ...

// --- 3 · CS8600 (+ CS8603): guardar un posible null en una variable que no lo admite ---
// internal static class LabNulos3
// {
//     public static Cliente Probar(Coche coche) { Cliente dueno = coche.Propietario; return dueno; }
// }
// Por qué: CS8600 en la asignación, y CS8603 al devolverla (el compilador sigue sabiendo que puede ser null).

// --- 4 · CS8625: pasar null literal a un parámetro sin '?' ---
// internal static class LabNulos4
// {
//     public static Cliente Probar() => new Cliente(null, "Ana");
// }

// --- 5 · CS0216 (+ CS0660, CS0661): si sobrescribes == tienes que sobrescribir también != ---
// internal sealed class LabNulos5
// {
//     public static bool operator ==(LabNulos5? a, LabNulos5? b) => a is null == b is null;
// }
// Por qué: CS0660 y CS0661 llegan a la vez: un == propio exige también Equals y GetHashCode (como en Cliente).

// --- 6 · CS8073: comparar con null un struct (siempre false) ---
// internal static class LabNulos6
// {
//     public static bool Probar(Neumatico n) => n == null;
// }
// Por qué: Neumatico nunca es null; el compilador avisa de que la comparación no sirve.

// --- 7 · CS1003: la sintaxis 'parametro!!' que proponía el artículo no existe ---
// internal static class LabNulos7
// {
//     public static string Probar(string texto!!) => texto;
// }
// Por qué: error de sintaxis; '!!' se retiró antes de publicar C# 11.
// Solución: ArgumentNullException.ThrowIfNull(texto);
