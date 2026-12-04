using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 31 del curso · El atributo [Flags]
// https://www.netmentor.es/entrada/atributo-flag-csharp
//
// Un enum normal guarda UNA opción. Un enum de bits guarda VARIAS: cada opción es un bit.
//   combinar   a | b          quitar     x & ~b         alternar   x ^ b
//   ¿tiene b?  (x & b) == b   (o x.HasFlag(b))         ¿alguno?   (x & m) != 0
//
// En el proyecto:
//   Equipamiento (enum [Flags] : ushort)   extras del coche, con packs (PackConfort, PackTecnologia)
//   Coche.Equipar / Desmontar               |= y &= ~
//   EquipamientoExtensions                  TieneTodo, TieneAlguno, Cantidad (PopCount), EsValido
//
// Corrección importante al artículo:
//   'FirstValue = 00, SecondValue = 01, ThirdValue = 10' NO son binarios: son números DECIMALES
//   (0, 1 y DIEZ). [Flags] no convierte nada en bits. En binario se escribe 0b10 (= 2). Paso 1.
// ============================================================================
public static class Leccion31Flags
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 31 · [Flags] ===");

        Paso1FlagsNoConvierteNada();
        Paso2EquipamientoDelCoche();
        Paso3QueHaceElAtributo();
        Paso4Trampas();
    }

    // Paso 1: el ejemplo del artículo, comprobado.
    private static void Paso1FlagsNoConvierteNada()
    {
        Console.WriteLine("\n--- Paso 1: [Flags] no convierte a binario ---");
        Console.WriteLine($"EjemploArticulo.ThirdValue = 10 → vale {(int)EjemploArticulo.ThirdValue} (decimal), en binario {Convert.ToString((int)EjemploArticulo.ThirdValue, 2)}");
        Console.WriteLine($"Con literal binario 0b10 → vale {(int)EjemploBinario.ThirdValue}");
        // Y como 10 = 0b1010 = 8 + 2, SecondValue | ThirdValue (= 11) ya no es una combinación limpia.
        Console.WriteLine($"Por eso se escriben potencias de 2: 1 << 0 = {1 << 0}, 1 << 1 = {1 << 1}, 1 << 2 = {1 << 2}, 1 << 7 = {1 << 7}");
    }

    // Paso 2: los extras de un coche.
    private static void Paso2EquipamientoDelCoche()
    {
        Console.WriteLine("\n--- Paso 2: el equipamiento de un coche ---");
        Coche coche = new("Skoda", "Octavia", 225m, 4, 150m, "Gasolina", "Delantera");

        coche.Equipar(Equipamiento.PackTecnologia);
        coche.Equipar(Equipamiento.AireAcondicionado | Equipamiento.TechoSolar);
        Mostrar("Pack tecnología + aire + techo");

        Console.WriteLine($"  ¿Tiene el PackTecnologia completo? {coche.Equipamiento.TieneTodo(Equipamiento.PackTecnologia)}");
        Console.WriteLine($"  ¿Tiene el PackConfort completo?    {coche.Equipamiento.TieneTodo(Equipamiento.PackConfort)}");
        Console.WriteLine($"  ¿Tiene algo del PackConfort?       {coche.Equipamiento.TieneAlguno(Equipamiento.PackConfort)}");

        coche.Desmontar(Equipamiento.TechoSolar | Equipamiento.CamaraTrasera);
        Mostrar("Desmontar techo y cámara (&= ~)");

        Equipamiento alternado = coche.Equipamiento ^ Equipamiento.Navegador;   // ^ (XOR): si estaba, lo quita; si no, lo pone
        Console.WriteLine($"  ^ Navegador → {alternado} · otra vez ^ Navegador → {alternado ^ Equipamiento.Navegador}");

        // Un filtro sobre el catálogo: "coches con sensores O cámara".
        Coche[] stock =
        [
            coche,
            new("Dacia", "Duster", 180m, 4, 130m, "Gasolina", "Total"),
            new("Kia", "Sportage", 200m, 4, 160m, "Híbrido", "Total"),
        ];
        stock[2].Equipar(Equipamiento.PackConfort | Equipamiento.CamaraTrasera);
        IEnumerable<string> conAyudaAparcar = stock
            .Where(c => c.Equipamiento.TieneAlguno(Equipamiento.SensoresAparcamiento | Equipamiento.CamaraTrasera))
            .Select(c => c.Modelo);
        Console.WriteLine($"  Con sensores o cámara: {string.Join(", ", conAyudaAparcar)}");

        void Mostrar(string paso) =>
            Console.WriteLine($"  {paso}: {coche.Equipamiento} · {(ushort)coche.Equipamiento} = 0b{Convert.ToString((ushort)coche.Equipamiento, 2).PadLeft(8, '0')} · {coche.Equipamiento.Cantidad} extras");
    }

    // Paso 3: lo que el atributo cambia de verdad: ToString y Parse.
    private static void Paso3QueHaceElAtributo()
    {
        Console.WriteLine("\n--- Paso 3: qué cambia el atributo ---");
        // Mismo valor (1 | 4 = 5) en un enum con [Flags] y en otro igual sin él.
        Console.WriteLine($"Con [Flags]: {(Equipamiento)5} · sin [Flags]: {(SinFlags)5}");
        // Si una combinación tiene nombre propio, ToString usa ese nombre.
        Console.WriteLine($"Aire | Asientos | Crucero → {Equipamiento.AireAcondicionado | Equipamiento.AsientosCalefactables | Equipamiento.ControlCrucero}");

        // Parse lee la lista separada por comas (útil para configuración o una columna de texto).
        Equipamiento leido = Enum.Parse<Equipamiento>("Navegador, TechoSolar");
        Console.WriteLine($"Enum.Parse(\"Navegador, TechoSolar\") → {(ushort)leido}");

        // Para guardar en una base de datos: el número (2 bytes), no el texto. Y al leer, validar.
        Console.WriteLine($"Extras sueltos de PackConfort: {string.Join(" + ", Equipamiento.PackConfort.Extras)}");
    }

    // Paso 4: trampas.
    private static void Paso4Trampas()
    {
        Console.WriteLine("\n--- Paso 4: trampas ---");

        // a) HasFlag(0) siempre es true: (x & 0) == 0 para cualquier x.
        Console.WriteLine($"Ninguno.HasFlag(Ninguno) = {Equipamiento.Ninguno.HasFlag(Equipamiento.Ninguno)} · TechoSolar.HasFlag(Ninguno) = {Equipamiento.TechoSolar.HasFlag(Equipamiento.Ninguno)}");

        // b) == con un enum de bits casi nunca es lo que se quiere (el 'if (permisos == Create)' del artículo).
        Equipamiento e = Equipamiento.Navegador | Equipamiento.TechoSolar;
        Console.WriteLine($"e == Navegador → {e == Equipamiento.Navegador} · e.HasFlag(Navegador) → {e.HasFlag(Equipamiento.Navegador)}");

        // c) Cualquier número cabe en el enum, exista o no.
        Equipamiento raro = (Equipamiento)300;
        Console.WriteLine($"(Equipamiento)300 → \"{raro}\" · IsDefined: {Enum.IsDefined(raro)} · EsValido: {raro.EsValido}");
        try
        {
            new Coche().Equipar(raro);
        }
        catch (ArgumentOutOfRangeException)
        {
            Console.WriteLine("Coche.Equipar((Equipamiento)300) → ArgumentOutOfRangeException");
        }

        // d) IsDefined no sirve para combinaciones.
        Console.WriteLine($"Enum.IsDefined(Aire | Techo) = {Enum.IsDefined(Equipamiento.AireAcondicionado | Equipamiento.TechoSolar)} (es válido, pero no tiene nombre propio)");

        // e) HasFlag hacía boxing en .NET Framework (lento). Desde .NET Core 2.1 el JIT lo convierte en (x & f) == f.
    }
}

[Flags]
internal enum EjemploArticulo
{
    FirstValue = 00,
    SecondValue = 01,
    ThirdValue = 10,   // ¡diez!
}

[Flags]
internal enum EjemploBinario
{
    FirstValue = 0b00,
    SecondValue = 0b01,
    ThirdValue = 0b10,
}

internal enum SinFlags
{
    AireAcondicionado = 1,
    Navegador = 2,
    SensoresAparcamiento = 4,
}

// ============================================================================
// Laboratorio de errores (lección 31)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0266: un int no se convierte solo a enum ---
// internal static class LabFlags1
// {
//     public static Equipamiento Probar() { Equipamiento e = 3; return e; }
// }
// Por qué: solo el literal 0 se convierte implícitamente. Con cualquier otro número: (Equipamiento)3.

// --- 2 · CS0019: && no existe entre enums (es & para bits) ---
// internal static class LabFlags2
// {
//     public static Equipamiento Probar(Equipamiento a, Equipamiento b) => a && b;
// }

// --- 3 · CS0031: el valor no cabe en el tipo subyacente (ushort: 0..65535) ---
// [Flags]
// internal enum LabFlags3 : ushort
// {
//     Bit16 = 1 << 16,
// }

// --- 4 · CS0019: no se puede combinar con | un enum con OTRO enum ---
// internal static class LabFlags4
// {
//     public static Equipamiento Probar() => Equipamiento.Navegador | SinFlags.Navegador;
// }
