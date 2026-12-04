using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using AutoShop.Store;
using AutoShop.Store.Presupuestos;
using AutoShop.Store.Textos;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests.Avanzado;

// Avanzado 14 · Los textos dependen del idioma del CLIENTE, nunca de la máquina donde se ejecutan los tests.
// (Comprobado ejecutando la suite con LC_ALL=de_DE.UTF-8 y tr_TR.UTF-8: antes fallaban 4 tests, ahora ninguno.)
public partial class LocalizacionTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);   // +30 días = 03/01/2027

    private static async Task<string> AvisoPara(string? idioma)
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        if (idioma is not null)
        {
            coche.Propietario = new Cliente("12345678Z", "Ana") { Idioma = CultureInfo.GetCultureInfo(idioma) };
        }

        NotificadorEspia espia = new();
        await new ServicioInspeccion(new RepositorioStub(coche), espia, new RelojFalso(Inicio))
            .InspeccionarAsync("1234 BCD", ["Frenos"], "ana@example.com");
        return Assert.Single(espia.Enviados).Mensaje;
    }

    [Fact]
    public async Task Aviso_SinPropietario_EnEspanol() =>
        Assert.Equal("Seat León (1234 BCD) no ha superado la inspección: Frenos. Plazo para repararlo: 03/01/2027.", await AvisoPara(null));

    [Fact]
    public async Task Aviso_EnPortugues() =>
        Assert.Equal("O seu Seat León (1234 BCD) não passou na inspeção: Frenos. Prazo para a reparação: 03/01/2027.", await AvisoPara("pt-PT"));

    // Mismo texto (recursos "en"), distinta FECHA: el formato sale de la cultura concreta.
    [Theory]
    [InlineData("en-GB", "03/01/2027")]
    [InlineData("en-US", "1/3/2027")]
    public async Task Aviso_EnIngles_ConLaFechaDeCadaPais(string idioma, string fecha) =>
        Assert.Equal($"Your Seat León (1234 BCD) did not pass the inspection: Frenos. Please have it repaired by {fecha}.", await AvisoPara(idioma));

    // Fallback: pt-BR no tiene recursos propios → usa "pt". Alemán no tiene ninguno → texto neutro (español)
    // pero la fecha sigue siendo alemana.
    [Fact]
    public async Task Aviso_SinRecursosDelIdioma_CaeAlPadreOAlNeutro()
    {
        Assert.StartsWith("O seu Seat León", await AvisoPara("pt-BR"), StringComparison.Ordinal);
        Assert.Equal("Seat León (1234 BCD) no ha superado la inspección: Frenos. Plazo para repararlo: 03.01.2027.", await AvisoPara("de-DE"));
    }

    [Fact]
    public void Saludo_UnaClaveSinTraducir_SaleDelNeutro()
    {
        Assert.Equal("Hello, Ana", TextosTaller.Saludo(new Cliente("12345678Z", "Ana") { Idioma = CultureInfo.GetCultureInfo("en-GB") }));
        Assert.Equal("Hola, Ana", TextosTaller.Saludo(new Cliente("12345678Z", "Ana") { Idioma = CultureInfo.GetCultureInfo("pt-PT") }));   // pt no la tiene
    }

    // La moneda es del importe: euros también para quien lee en inglés. Lo que cambia es CÓMO se escribe.
    [Theory]
    [InlineData("es-ES", "1.234,50 €")]
    [InlineData("en-GB", "€1,234.50")]
    [InlineData("de-DE", "1.234,50 €")]
    public void Euros_UsaElFormatoDelIdiomaPeroSiempreEuros(string idioma, string esperado) =>
        Assert.Equal(esperado, EspaciosNormales(TextosTaller.Euros(1234.5m, CultureInfo.GetCultureInfo(idioma))));

    // Los datos de cultura vienen de ICU, y su versión cambia con el sistema: el espacio antes de "€" es un espacio
    // normal en macOS y uno de no separación (U+00A0) en otras versiones. Se compara sin depender de cuál.
    private static string EspaciosNormales(string texto) => string.Concat(texto.Select(c => char.IsWhiteSpace(c) ? ' ' : c));

    [Fact]
    public void Presupuesto_ResumenEnIngles()
    {
        Presupuesto presupuesto = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Frenos", 82.5m);

        Assert.Equal("Estimate total for Seat León: €82.50", presupuesto.Resumen(CultureInfo.GetCultureInfo("en-GB")));
    }

    // --- Coherencia de los recursos: errores de traducción que el compilador no ve ---

    public static TheoryData<string> CulturasTraducidas() => ["en", "pt"];

    [Theory]
    [MemberData(nameof(CulturasTraducidas))]
    public void Traducciones_NoTienenClavesQueNoExistanEnElNeutro(string cultura)
    {
        Dictionary<string, string> neutro = Textos(CultureInfo.InvariantCulture);
        Assert.All(Textos(CultureInfo.GetCultureInfo(cultura)).Keys, clave => Assert.Contains(clave, neutro.Keys));
    }

    // Si una traducción se olvida {2}, nadie se entera; si usa {5} y solo hay 5 valores, FormatException en producción.
    // Se comprueba que cada traducción usa los MISMOS números de marcador. El FORMATO sí puede cambiar: el español
    // fija {4:dd/MM/yyyy} y el inglés usa {4:d}, el formato corto de cada país (en-GB 03/01/2027, en-US 1/3/2027).
    [Theory]
    [MemberData(nameof(CulturasTraducidas))]
    public void Traducciones_UsanLosMismosMarcadoresQueElNeutro(string cultura)
    {
        Dictionary<string, string> neutro = Textos(CultureInfo.InvariantCulture);
        foreach ((string clave, string traduccion) in Textos(CultureInfo.GetCultureInfo(cultura)))
        {
            Assert.Equal(Marcadores(neutro[clave]), Marcadores(traduccion));
        }
    }

    private static Dictionary<string, string> Textos(CultureInfo cultura)
    {
        ResourceManager recursos = new("AutoShop.Store.Textos.Mensajes", typeof(TextosTaller).Assembly);
        ResourceSet conjunto = recursos.GetResourceSet(cultura, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException($"No hay recursos para '{cultura.Name}'.");
        return conjunto.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static string[] Marcadores(string plantilla) =>
        [.. Marcador().Matches(plantilla).Select(m => m.Groups["n"].Value).Order(StringComparer.Ordinal)];

    [GeneratedRegex(@"\{(?<n>\d+)(:[^}]*)?\}")]
    private static partial Regex Marcador();
}
