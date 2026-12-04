using System.Reflection;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 34 del curso · La palabra clave 'field' (C# 14)
// https://www.netmentor.es/entrada/field-keyword
//
// Propiedad automática:       public int Cilindrada { get; set; }             (campo oculto, sin lógica)
// Con lógica, hasta C# 13:    private int _cilindrada;  + get/set que lo usan (campo escrito a mano)
// Con 'field', C# 14:         public int Cilindrada { get; set => field = Validar(value); }
//
// 'field' es el campo que el compilador crea para ESA propiedad. Solo existe dentro de sus accesores.
//
// En el proyecto (migrado en esta lección):
//   Vehiculo.VelocidadMaxima / VelocidadActual   dos campos manuales menos; la regla pasa por los setters
//   Moto.Cilindrada                              ARREGLA un fallo: el setter público no validaba
//   Coche.Neumaticos                             inicialización perezosa: field ??= ...
// ============================================================================
public static class Leccion34FieldKeyword
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 34 · field ===");

        Paso1ValidacionEnElSetter();
        Paso2Perezosa();
        Paso3ElCampoEsPrivadoDeLaPropiedad();
        Paso4Trampas();
    }

    // Paso 1: el fallo que tenía Moto.Cilindrada, y el invariante de Vehiculo.
    private static void Paso1ValidacionEnElSetter()
    {
        Console.WriteLine("\n--- Paso 1: validar en el setter sin campo manual ---");
        Moto moto = new("Suzuki", "SV650", 210m, 2, 76m, "Gasolina", 645);
        try
        {
            moto.Cilindrada = 0;   // antes de esta lección, compilaba y funcionaba: una moto de 0 cc
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"moto.Cilindrada = 0 → ArgumentOutOfRangeException ({ex.ParamName}) · sigue en {moto.Cilindrada} cc");
        }

        Coche coche = new("Hyundai", "i30", 200m, 4, 120m, "Gasolina", "Delantera") { VelocidadActual = 180m };
        coche.VelocidadMaxima = 120m;   // la regla: la actual se recorta (ahora pasando por SU setter)
        Console.WriteLine($"Velocidad 180 y bajar la máxima a 120 → actual {coche.VelocidadActual}");
        coche.VelocidadActual = -20m;
        Console.WriteLine($"VelocidadActual = -20 → {coche.VelocidadActual} (Math.Clamp en el setter)");
    }

    // Paso 2: inicialización perezosa. El objeto se crea la primera vez que se pide, y se reutiliza.
    private static void Paso2Perezosa()
    {
        Console.WriteLine("\n--- Paso 2: field ??= (perezosa) ---");
        Coche coche = new();
        IReadOnlyList<Neumatico> primera = coche.Neumaticos;
        IReadOnlyList<Neumatico> segunda = coche.Neumaticos;
        Console.WriteLine($"Coche.Neumaticos dos veces → ¿el mismo objeto? {ReferenceEquals(primera, segunda)}");
        // Ojo: ??= no es seguro con varios hilos a la vez (dos podrían crear la vista). Para eso, Lazy<T>.
    }

    // Paso 3: el campo existe (con un nombre que C# no deja escribir), pero solo la propiedad lo usa.
    private static void Paso3ElCampoEsPrivadoDeLaPropiedad()
    {
        Console.WriteLine("\n--- Paso 3: el campo por dentro ---");
        IEnumerable<string> campos = typeof(Moto)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(f => f.Name);
        Console.WriteLine($"Campos privados de Moto: {string.Join(", ", campos)}");
        // <Cilindrada>k__BackingField es el MISMO nombre que usa una propiedad automática: '<' y '>' no son
        // válidos en C#, así que nadie puede escribirlo. Y 'field' fuera de los accesores no existe (CS0103):
        // ni el resto de la clase puede saltarse la validación. Con '_cilindrada' sí se podía.
    }

    // Paso 4: dos trampas.
    private static void Paso4Trampas()
    {
        Console.WriteLine("\n--- Paso 4: trampas ---");

        // a) Un INICIALIZADOR escribe directamente en el campo: NO pasa por el setter.
        Revision revision = new();
        Console.WriteLine($"Inicializador '= -3' con setter que valida → Kilometraje = {revision.Kilometraje} (¡no validó!)");
        try
        {
            revision.Kilometraje = -3;
        }
        catch (ArgumentOutOfRangeException)
        {
            Console.WriteLine("La misma asignación por el setter → ArgumentOutOfRangeException");
        }

        // b) Código antiguo con un miembro llamado 'field': dentro de un accesor, 'field' ya es la palabra clave.
        ConCampoLlamadoField antiguo = new();
        antiguo.Nombre = "ITV";
        Console.WriteLine($"Miembro 'field' = \"{antiguo.Leer()}\" · propiedad = \"{antiguo.Nombre}\" (usa @field o this.field para el miembro)");
    }
}

internal sealed class Revision
{
    public int Kilometraje
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            field = value;
        }
    } = -3;   // ← va directo al campo
}

#pragma warning disable IDE1006, CA1051
internal sealed class ConCampoLlamadoField
{
    private string field = "(miembro antiguo)";

    public string Nombre
    {
        get;
        set
        {
            // El compilador AVISA de la ambigüedad (CS9258, error aquí por TreatWarningsAsErrors):
            // "aquí 'field' es la palabra clave, no tu miembro". Se silencia porque es justo lo que se enseña.
#pragma warning disable CS9258
            field = value;               // la palabra clave: el campo de Nombre
#pragma warning restore CS9258
            this.field += $" / {value}";  // el miembro privado llamado 'field' (también vale @field)
        }
    } = "";

    public string Leer() => field;      // fuera de un accesor, 'field' es el miembro de siempre
}
#pragma warning restore IDE1006, CA1051

// ============================================================================
// Laboratorio de errores (lección 34)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0103: 'field' solo existe dentro de los accesores de una propiedad ---
// internal sealed class LabField1
// {
//     public int Plazas { get; set => field = value; }
//     public void Reiniciar() => field = 0;
// }

// --- 2 · CS0200: un get automático sin set es de solo lectura (como siempre) ---
// internal static class LabField2
// {
//     public static void Probar(Coche coche) => coche.Neumaticos = [];
// }

// --- 3 · CS9258 (+ CS0649): un miembro llamado 'field' y la palabra clave en un accesor (el caso del paso 4b sin #pragma) ---
// internal sealed class LabField3
// {
//     private int field;
//     public int Plazas { get; set => field = value + this.field; }
// }
// Por qué: CS0649 sale porque el miembro 'field' nunca se asigna: el 'field = value' escribe en el campo de Plazas.
// Solución: renombrar el miembro, o escribir @field / this.field cuando se quiere el miembro.
