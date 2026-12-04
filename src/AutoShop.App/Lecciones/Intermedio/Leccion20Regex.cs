using System.Diagnostics;
using System.Text.RegularExpressions;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 20 del curso · Expresiones regulares
// https://www.netmentor.es/entrada/expresiones-regulares
//
// Un patrón describe la FORMA de un texto. Los 5 métodos del artículo:
//   IsMatch → bool · Match → el primero · Matches → todos · Replace → sustituir · Split → partir
//
// Patrones del proyecto (con [GeneratedRegex]) en AutoShop.Store/Patrones.cs.
// ============================================================================
public static class Leccion20Regex
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 20 · Expresiones regulares ===");

        Paso1ValidarMatriculas();
        Paso2GruposConNombre();
        Paso3MatchesReplaceSplit();
        Paso4Trampas();
        Paso5Rendimiento();
    }

    // Paso 1: IsMatch con anclas para VALIDAR un campo completo.
    private static void Paso1ValidarMatriculas()
    {
        Console.WriteLine("\n--- Paso 1: validar matrículas ---");
        string[] entradas = ["1234 BCD", "1234-bcd", "1234BCD", "1234 ABC", "123 BCD", "matrícula 1234 BCD"];

        foreach (string entrada in entradas)
        {
            Console.WriteLine($"  {entrada,-20} → {(Patrones.EsMatricula(entrada) ? "válida" : "no válida")}");
        }
        // "1234 ABC": la A es vocal; las matrículas españolas no llevan vocales (ni Ñ ni Q).
        // "matrícula 1234 BCD": contiene una matrícula, pero NO es una matrícula → gracias a ^ y \z.

        Console.WriteLine($"Bastidor WVWZZZ1JZXW000001 → {Patrones.Bastidor().IsMatch("WVWZZZ1JZXW000001")}");
        Console.WriteLine($"Bastidor con O (se confunde con 0) → {Patrones.Bastidor().IsMatch("WVWZZZ1JZXO000001")}");
    }

    // Paso 2: Match y grupos. Extraer partes del texto, no solo comprobarlo.
    private static void Paso2GruposConNombre()
    {
        Console.WriteLine("\n--- Paso 2: grupos con nombre ---");

        Match m = Patrones.Matricula().Match("4821-fgh");
        Console.WriteLine($"Success: {m.Success} · número: {m.Groups["numero"].Value} · letras: {m.Groups["letras"].Value}");
        Console.WriteLine($"Normalizada: {Patrones.NormalizarMatricula("4821-fgh")}");

        // Una ficha de fabricante con espacios y decimales: Split('=') no basta, una regex sí.
        string ficha = "par = 124.5; peso=195 ;  asiento =830";
        foreach (Match campo in Patrones.CampoFicha().Matches(ficha))
        {
            Console.WriteLine($"  [{campo.Index,2}] {campo.Groups["clave"].Value,-8} = {decimal.Parse(campo.Groups["valor"].Value, System.Globalization.CultureInfo.InvariantCulture)}");
        }
    }

    // Paso 3: Matches, Replace y Split.
    private static void Paso3MatchesReplaceSplit()
    {
        Console.WriteLine("\n--- Paso 3: Matches, Replace, Split ---");
        string parte = "Entrada 4821 FGH a las 9:15, salida 7310-KLM a las 11:40; 4821 FGH vuelve mañana";

        // Matches + LINQ (MatchCollection es IEnumerable<Match>).
        IEnumerable<string> horas = Regex.Matches(parte, @"\b([0-9]{1,2}):([0-9]{2})\b").Select(x => x.Value);
        Console.WriteLine($"Horas: {string.Join(", ", horas)}");

        // Replace con grupos: tapar las cifras de las matrículas antes de escribir un log.
        Console.WriteLine($"Anonimizado: {Patrones.AnonimizarMatriculas(parte)}");

        // Replace con una función (MatchEvaluator): el reemplazo se calcula para cada coincidencia.
        string en24h = Regex.Replace(parte, @"\b([0-9]{1,2}):([0-9]{2})\b",
            x => $"{int.Parse(x.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture):00}h{x.Groups[2].Value}");
        Console.WriteLine($"Horas con formato: {en24h}");

        // Split por varios separadores a la vez: coma, punto y coma o " y ".
        string[] observaciones = Regex.Split("frenos, luces;neumáticos y aceite", @"\s*(?:,|;|\by\b)\s*");
        Console.WriteLine($"Split: [{string.Join("] [", observaciones)}]");
    }

    // Paso 4: errores típicos que el artículo no menciona.
    private static void Paso4Trampas()
    {
        Console.WriteLine("\n--- Paso 4: trampas ---");

        // a) Sin anclas, IsMatch busca EN CUALQUIER PARTE.
        Console.WriteLine($"Sin anclas: IsMatch(\"código 98765 BCDX\", \"[0-9]{{4}} [B-Z]{{3}}\") = {Regex.IsMatch("código 98765 BCDX", "[0-9]{4} [B-Z]{3}")}");

        // b) $ acepta un salto de línea al final; \z no.
        Console.WriteLine($"\"1234BCD\\n\" con $ → {Regex.IsMatch("1234BCD\n", "^[0-9]{4}[B-Z]{3}$")} · con \\z → {Regex.IsMatch("1234BCD\n", @"^[0-9]{4}[B-Z]{3}\z")}");

        // c) \d no es solo 0-9: incluye cifras de cualquier alfabeto Unicode.
        Console.WriteLine($"\\d con '١٢٣٤' (árabe) → {Regex.IsMatch("١٢٣٤", @"^\d{4}\z")} · [0-9] → {Regex.IsMatch("١٢٣٤", "^[0-9]{4}\\z")}");

        // d) Un cuantificador que acepta "nada" (*) encuentra coincidencias VACÍAS en todas partes.
        Console.WriteLine($"Matches(\"ab12\", \\d*) da {Regex.Matches("ab12", @"\d*").Count} coincidencias (3 vacías + \"12\"); con \\d+ da {Regex.Matches("ab12", @"\d+").Count}");

        // e) Caracteres especiales: el punto es "cualquier carácter". Para buscar un punto literal, \. o Regex.Escape.
        Console.WriteLine($"\"netmentorXes\" con netmentor.es → {Regex.IsMatch("netmentorXes", "netmentor.es")} · escapado: {Regex.IsMatch("netmentorXes", Regex.Escape("netmentor.es"))}");
    }

    // Paso 5: rendimiento y seguridad.
    private static void Paso5Rendimiento()
    {
        Console.WriteLine("\n--- Paso 5: rendimiento y backtracking ---");

        // a) Retroceso catastrófico: (a+)+ ante un texto que casi encaja prueba 2^n combinaciones.
        //    Con entradas de usuario es un ataque de denegación de servicio (ReDoS).
        //    Defensa 1: un tiempo máximo (matchTimeout).
        string ataque = new string('a', 28) + "!";
        Stopwatch reloj = Stopwatch.StartNew();
        try
        {
            Regex.IsMatch(ataque, "^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(100));
        }
        catch (RegexMatchTimeoutException)
        {
            Console.WriteLine($"(a+)+$ con 28 'a' y '!' → RegexMatchTimeoutException tras {reloj.ElapsedMilliseconds} ms");
        }

        //    Defensa 2: RegexOptions.NonBacktracking (.NET 7): otro motor, tiempo lineal garantizado.
        reloj.Restart();
        bool resultado = Regex.IsMatch(ataque, "^(a+)+$", RegexOptions.NonBacktracking);
        Console.WriteLine($"Mismo patrón con NonBacktracking → {resultado} en {reloj.Elapsed.TotalMilliseconds:F2} ms");

        // b) Las 3 formas de usar un patrón muchas veces (200.000 validaciones).
        const int veces = 200_000;
        string[] muestras = ["1234 BCD", "9876-xyz", "12AB CDE"];
        Regex interpretada = new(@"^[0-9]{4}[ -]?[BCDFGHJKLMNPRSTVWXYZ]{3}\z", RegexOptions.IgnoreCase);
        Regex compilada = new(@"^[0-9]{4}[ -]?[BCDFGHJKLMNPRSTVWXYZ]{3}\z", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        Console.WriteLine($"  interpretada (new Regex):        {Medir(s => interpretada.IsMatch(s)):F1} ms");
        Console.WriteLine($"  Compiled (IL en ejecución):      {Medir(s => compilada.IsMatch(s)):F1} ms");
        Console.WriteLine($"  [GeneratedRegex] (al compilar):  {Medir(Patrones.EsMatricula):F1} ms");
        // Orientativo. Compiled y Generated suelen ir a la par en ejecución; la diferencia es que
        // Compiled paga su coste al ARRANCAR (genera IL) y Generated no paga nada.

        double Medir(Func<string, bool> validar)
        {
            Stopwatch r = Stopwatch.StartNew();
            for (int i = 0; i < veces; i++)
            {
                _ = validar(muestras[i % muestras.Length]);
            }
            return r.Elapsed.TotalMilliseconds;
        }
    }
}

// ============================================================================
// Laboratorio de errores (lección 20)
// Con [GeneratedRegex] un patrón inválido se detecta AL COMPILAR. Con new Regex(...), al ejecutar.
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// (SYSLIB1045 —"usa [GeneratedRegex]"— es solo una SUGERENCIA del IDE, no un aviso: por eso el
//  new Regex(...) del paso 5 compila aunque el proyecto trate los avisos como errores.)

// --- 1 · SYSLIB1043: [GeneratedRegex] exige un método static partial que devuelva Regex ---
// internal static partial class LabRegex2
// {
//     [GeneratedRegex("[0-9]+")]
//     public static Regex Numeros() => new("[0-9]+");
// }

// --- 2 · SYSLIB1042 (+ CS8795): patrón inválido detectado AL COMPILAR (paréntesis sin cerrar) ---
// (CS8795 aparece porque el generador, al fallar, no escribe la otra mitad del método partial.)
// internal static partial class LabRegex3
// {
//     [GeneratedRegex("(?<numero>[0-9]{4}")]
//     public static partial Regex Roto();
// }
// Por qué: el generador analiza el patrón al compilar. Con new Regex("(?<numero>[0-9]{4}") compila y lanza RegexParseException al ejecutar.
