using System.Globalization;
using System.Resources;

[assembly: NeutralResourcesLanguage("es")]   // los textos de Mensajes.resx (sin sufijo) están en español

namespace AutoShop.Store.Textos;

// ============================================================================
// Avanzado 14 · Textos para el cliente en SU idioma.
// https://www.netmentor.es/entrada/localizacion-idiomas-dotnet
//
// Dos cosas distintas que se suelen mezclar:
//   - TRADUCIR (CurrentUICulture, recursos .resx): qué palabras se usan.
//   - FORMATEAR (CurrentCulture, IFormatProvider): cómo se escriben fechas, números y monedas.
// Aquí las dos salen del idioma del DESTINATARIO (Cliente.Idioma), no de la máquina donde corre el programa:
// un servidor en Madrid envía el aviso a un cliente de Lisboa en portugués y con fechas portuguesas.
//
// Cadena de búsqueda de un texto (fallback): pt-BR → pt → neutro (es). Si una clave no está en pt, sale en español.
// ============================================================================
public static class TextosTaller
{
    public static CultureInfo IdiomaPorDefecto { get; } = CultureInfo.GetCultureInfo("es-ES");

    // Los idiomas que tienen recursos propios (además del neutro).
    public static IReadOnlyList<CultureInfo> Idiomas { get; } =
        [IdiomaPorDefecto, CultureInfo.GetCultureInfo("en-GB"), CultureInfo.GetCultureInfo("pt-PT")];

    // GetString(clave, cultura) en vez de las propiedades generadas (Mensajes.InspeccionDesfavorable): esas usan una
    // cultura ESTÁTICA compartida (Mensajes.Culture), que no sirve cuando cada aviso va a un cliente distinto.
    // nameof(...) mantiene la comprobación en compilación de que la clave existe.
    internal static string Formatear(string clave, CultureInfo idioma, params object?[] valores)
    {
        ArgumentNullException.ThrowIfNull(idioma);
        string plantilla = Mensajes.ResourceManager.GetString(clave, idioma)
            ?? throw new MissingManifestResourceException($"Falta el texto '{clave}'.");
        return string.Format(idioma, plantilla, valores);
    }

    public static string Saludo(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        return Formatear(nameof(Mensajes.Saludo), cliente.Idioma, cliente.Nombre);
    }

    // La MONEDA es del importe, no del lector: un presupuesto en euros sigue siendo en euros para un cliente inglés.
    // {0:C} con en-GB escribiría "£1,234.50" (¡otra moneda!). Se toma el formato del idioma (separadores, posición
    // del símbolo) y se cambia solo el símbolo.
    public static string Euros(decimal importe, CultureInfo idioma)
    {
        ArgumentNullException.ThrowIfNull(idioma);
        NumberFormatInfo formato = (NumberFormatInfo)idioma.NumberFormat.Clone();
        formato.CurrencySymbol = "€";
        return importe.ToString("C", formato);
    }
}
