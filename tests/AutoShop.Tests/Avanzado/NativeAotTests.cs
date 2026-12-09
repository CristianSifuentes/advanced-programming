using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using AutoShop.Cli;
using AutoShop.Store;

namespace AutoShop.Tests.Avanzado;

// Avanzado 18 · La herramienta AOT se prueba como cualquier código: ComandosTaller recibe los argumentos y dos
// TextWriter. (Que el binario NATIVO funcione se comprueba publicándolo: ver la lección 18 en el README.)
public class NativeAotTests
{
    private static async Task<(int Codigo, string Salida, string Errores)> Ejecutar(params string[] args)
    {
        using StringWriter salida = new();
        using StringWriter errores = new();
        int codigo = await ComandosTaller.EjecutarAsync(args, salida, errores);
        return (codigo, salida.ToString(), errores.ToString());
    }

    [Fact]
    public async Task Matriculas_NormalizaOrdenaPorAntiguedadYAvisaDeLasInvalidas()
    {
        (int codigo, string salida, string errores) = await Ejecutar("matriculas", "1234-bcd", "0000 bbc", "9999BBB", "12A4BCD");

        Assert.Equal(ComandosTaller.ErrorDeDatos, codigo);
        Assert.Equal(["9999 BBB", "0000 BBC", "1234 BCD"], salida.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("12A4BCD", errores, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Presupuesto_EnElIdiomaPedidoYConPuntoDecimalSiempre()
    {
        (int codigo, string salida, _) = await Ejecutar("presupuesto", "Seat León", "Frenos=82.5", "Aceite=27.5", "--descuento", "0.1", "--idioma", "en-GB");

        Assert.Equal(ComandosTaller.Bien, codigo);
        Assert.EndsWith("Estimate total for Seat León: €99.00" + Environment.NewLine, salida, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("presupuesto", "Seat León", "Frenos")]                    // falta el importe
    [InlineData("campanas", "Seat", "León", "--url", "no es una url")]
    [InlineData("desconocido")]
    public async Task UsoIncorrecto_Devuelve2(params string[] args) =>
        Assert.Equal(ComandosTaller.UsoIncorrecto, (await Ejecutar(args)).Codigo);

    [Fact]
    public async Task Presupuesto_ConUnDescuentoFueraDePolitica_EsErrorDeDatos()
    {
        (int codigo, _, string errores) = await Ejecutar("presupuesto", "Seat León", "Frenos=82.5", "--descuento", "0.9");

        Assert.Equal(ComandosTaller.ErrorDeDatos, codigo);
        Assert.NotEmpty(errores);
    }

    // Lo incompatible con AOT está DECLARADO: quien lo use recibe el aviso del analizador.
    [Theory]
    [InlineData(typeof(Reportes), nameof(Reportes.MarcaDesdeDinamico))]
    public void LoQueUsaDynamic_EstaMarcadoConRequiresDynamicCode(Type tipo, string metodo) =>
        Assert.NotNull(tipo.GetMethod(metodo)!.GetCustomAttribute<RequiresDynamicCodeAttribute>());

    [Fact]
    public void FichaFabricante_SuConstructorEstaMarcado() =>
        Assert.NotNull(typeof(FichaFabricante).GetConstructor([typeof(string)])!.GetCustomAttribute<RequiresDynamicCodeAttribute>());
}
