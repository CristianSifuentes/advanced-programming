using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.Tests.Avanzado;

// Avanzado 05 · Una optimización solo vale si hace LO MISMO: la versión con spans se compara con la regex.
// La MEMORIA no se comprueba aquí: en Debug y con el JIT por niveles, GC.GetAllocatedBytesForCurrentThread
// cuenta reservas del propio runtime y da falsos fallos. Eso lo mide BenchmarkDotNet en Release.
public class RendimientoTests
{
    public static TheoryData<string> Textos =>
    [
        "1234 BCD", "1234-bcd", "1234bcd", "0000 ZZZ", "9876 xyz",
        "1234 BCDX", "123 BCD", "1234  BCD", "1234_BCD", "1234 BAD", "1234 ÑCD", "1234 QCD",
        "12A4 BCD", "١٢٣٤ BCD", "", " 1234 BCD", "1234 BCD ", "1234 BC", "abcd efg",
    ];

    [Theory]
    [MemberData(nameof(Textos))]
    public void NormalizarMatricula_ConSpans_DaLoMismoQueLaRegex(string texto) =>
        Assert.Equal(Patrones.NormalizarMatriculaConRegex(texto), Patrones.NormalizarMatricula(texto));

    [Fact]
    public void NormalizarMatricula_ConSpans_RechazaElSignoKelvinQueLaRegexAcepta()
    {
        const string ConKelvin = "1234 KBC";

        Assert.NotNull(Patrones.NormalizarMatriculaConRegex(ConKelvin));
        Assert.Null(Patrones.NormalizarMatricula(ConKelvin));
    }

    [Fact]
    public void Inspector_RevisarConEnumerateInvocationList_DaLoMismoQueGetInvocationList()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        coche.CambiarNeumatico(0, new Neumatico(1.6m, 85));
        ReglaInspeccion reglas = (ReglaInspeccion)Delegate.Combine([.. ReglasInspeccion.Basicas])!;

        Assert.Equal(InspectorOriginal.Revisar(reglas, coche), new Inspector(ReglasInspeccion.Basicas).Revisar(coche));
    }

    [Fact]
    public void Inspector_TotalReglas_CuentaLaListaDeInvocacion()
    {
        Inspector inspector = new(ReglasInspeccion.Basicas);
        inspector.Quitar(ReglasInspeccion.PresionBaja);

        Assert.Equal(2, inspector.TotalReglas);
        Assert.Equal(0, new Inspector().TotalReglas);
    }
}
