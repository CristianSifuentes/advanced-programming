using AutoShop.Store;

namespace AutoShop.Tests;

public class MotoTests
{
    private static Moto NuevaMoto(int cilindrada = 649, decimal hp = 68m) =>
        new("Kawasaki", "Z650", 190m, 2, hp, "Gasolina", cilindrada);

    // Los límites son donde suelen estar los bugs: se prueba justo en el límite y justo después.
    [Theory]
    [InlineData(50, 4, "AM")]
    [InlineData(51, 4, "A1")]
    [InlineData(125, 14, "A1")]     // 10,4 kW
    [InlineData(125, 15, "A2")]     // 11,2 kW: se pasa del límite de A1 por potencia
    [InlineData(649, 46, "A2")]     // 34,3 kW
    [InlineData(649, 68, "A")]      // 50,7 kW
    public void PermisoNecesario_SegunCilindradaYPotencia(int cilindrada, decimal hp, string permiso)
    {
        Moto moto = NuevaMoto(cilindrada, hp);

        Assert.Equal(permiso, moto.PermisoNecesario);
    }

    [Fact]
    public void Constructor_CilindradaCero_Lanza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NuevaMoto(cilindrada: 0));
    }

    [Fact]
    public void MotoNueva_NoEstaEvaluada()
    {
        Moto moto = NuevaMoto();

        Assert.False(moto.FueEvaluada);
        Assert.Null(moto.FechaEvaluacion);
        Assert.Null(moto.DiasDesdeEvaluacion);
        Assert.Equal("Pendiente de evaluación", moto.EstadoEvaluacion());
    }

    [Fact]
    public void Evaluar_GuardaResultadoObservacionesYFecha()
    {
        Moto moto = NuevaMoto();
        DateTime antes = DateTime.Now;

        moto.Evaluar(true, "Todo correcto");

        Assert.True(moto.EstaAprobado);
        Assert.Equal("Todo correcto", moto.Observaciones);
        // ⚠️ Con el reloj real (TimeProvider.System) el test no puede saber la hora EXACTA,
        // solo comprobar un intervalo. En la lección 18 se inyectó un TimeProvider en Moto:
        // ver MockDeClasesTests.Moto_ConRelojSimulado_GuardaLaFechaExacta.
        Assert.InRange(moto.FechaEvaluacion!.Value, antes, DateTime.Now);
    }
}
