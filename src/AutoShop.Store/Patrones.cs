using System.Text.RegularExpressions;

namespace AutoShop.Store;

// Lección 20 · Expresiones regulares.
//
// [GeneratedRegex] (.NET 7+): el patrón se convierte en código C# AL COMPILAR, con un generador de
// código fuente. Por eso la clase es 'partial': el compilador escribe la otra mitad.
// Ventajas frente a new Regex(...) o Regex.IsMatch(texto, patrón):
//   - Sin coste al arrancar: no hay que analizar el patrón ni generar IL en ejecución.
//   - Un patrón mal escrito es un ERROR DE COMPILACIÓN (SYSLIB1045 / análisis del generador), no una
//     excepción en producción.
//   - Se puede leer el código generado (en el IDE: "Ir a definición" sobre el método).
//
// Corrección al artículo: RegexOptions.Compiled NO compila "a binario durante la compilación".
// Genera IL en EJECUCIÓN, al crear el Regex (arranque más lento, ejecución más rápida).
// Lo que se compila de verdad al compilar es [GeneratedRegex].
public static partial class Patrones
{
    // Matrícula española actual: 4 cifras + 3 consonantes (sin vocales, Ñ ni Q), con espacio o guion opcional.
    //   ^ y \z   anclas: TODO el texto debe ser la matrícula (sin ellas, "xx1234BCDxx" también encajaría)
    //   \z y no $: $ también acepta un salto de línea final ("1234BCD\n" pasaría)
    //   [0-9] y no \d: \d acepta cifras de otros alfabetos ('٣' árabe), [0-9] solo las ASCII
    //   (?<numero>...) grupo con nombre: luego se lee con match.Groups["numero"]
    [GeneratedRegex(@"^(?<numero>[0-9]{4})[ -]?(?<letras>[BCDFGHJKLMNPRSTVWXYZ]{3})\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    public static partial Regex Matricula();

    // Número de bastidor (VIN): 17 caracteres, letras y cifras, sin I, O ni Q (se confundirían con 1 y 0).
    [GeneratedRegex(@"^[A-HJ-NPR-Z0-9]{17}\z")]
    public static partial Regex Bastidor();

    // Una matrícula DENTRO de un texto (sin anclas ^ \z), para buscarlas y anonimizarlas.
    // \b = límite de palabra: que no sea parte de un número o palabra más larga.
    [GeneratedRegex(@"\b([0-9]{4})[ -]?([BCDFGHJKLMNPRSTVWXYZ]{3})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MatriculaEnTexto();

    // "clave=valor" de una ficha de fabricante, con espacios opcionales y decimales.
    [GeneratedRegex(@"(?<clave>[a-záéíóúñ]+)\s*=\s*(?<valor>[0-9]+(?:\.[0-9]+)?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    public static partial Regex CampoFicha();

    public static bool EsMatricula(string texto) => Matricula().IsMatch(texto);

    // Normaliza "1234-bcd", "1234 BCD" o "1234bcd" → "1234 BCD" usando los grupos con nombre.
    public static string? NormalizarMatricula(string texto)
    {
        Match m = Matricula().Match(texto);
        return m.Success
            ? $"{m.Groups["numero"].Value} {m.Groups["letras"].Value.ToUpperInvariant()}"
            : null;
    }

    // Replace con sustitución: $2 es el segundo grupo (las letras). Las cifras se tapan.
    // Útil para no guardar matrículas completas en logs (datos personales).
    public static string AnonimizarMatriculas(string texto) =>
        MatriculaEnTexto().Replace(texto, "**** $2");
}
