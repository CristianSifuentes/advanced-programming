using AutoShop.Store;

namespace AutoShop.Tests;

// Tests del encapsulamiento de Vehiculo (lección 3). Se prueban a través de Coche porque Vehiculo
// es abstracta: un test unitario prueba el comportamiento, y Coche no lo cambia.
public class VehiculoTests
{
    private static Coche NuevoCoche(decimal velocidadMaxima = 200m) =>
        new("Seat", "León", velocidadMaxima, 4, 150m, "Gasolina", "Delantera");

    [Theory]
    [InlineData(100, 100)]   // dentro del rango: se guarda tal cual
    [InlineData(-5, 0)]      // negativa: se corrige a 0
    [InlineData(999, 200)]   // por encima de la máxima: se recorta
    public void VelocidadActual_AlAsignar_SeMantieneEntreCeroYLaMaxima(decimal pedida, decimal esperada)
    {
        Coche coche = NuevoCoche();

        coche.VelocidadActual = pedida;

        Assert.Equal(esperada, coche.VelocidadActual);
    }

    [Fact]
    public void VelocidadMaxima_AlBajarPorDebajoDeLaActual_RecortaLaActual()
    {
        Coche coche = NuevoCoche();
        coche.VelocidadActual = 180m;

        coche.VelocidadMaxima = 120m;

        Assert.Equal(120m, coche.VelocidadActual);
    }

    [Fact]
    public void VelocidadMaxima_Negativa_Lanza()
    {
        Coche coche = NuevoCoche();

        Assert.Throws<ArgumentOutOfRangeException>(() => coche.VelocidadMaxima = -1m);
    }

    [Fact]
    public void VelocidadMarcada_EnMarcha_SumaElErrorDelVelocimetro()
    {
        Coche coche = NuevoCoche();
        coche.VelocidadActual = 100m;

        // ErrorVelocimetro es internal: este proyecto lo ve gracias a
        // <InternalsVisibleTo Include="AutoShop.Tests" /> en AutoShop.Store.csproj.
        // Así el test no repite el "2" a mano: si cambia la calibración, el test sigue siendo correcto.
        Assert.Equal(100m + Vehiculo.ErrorVelocimetro, coche.VelocidadMarcada);
    }

    [Fact]
    public void VelocidadMarcada_Parado_EsCero()
    {
        Assert.Equal(0m, NuevoCoche().VelocidadMarcada);
    }

    [Fact]
    public void ToString_EnCualquierDerivada_UsaElFormatoDeVehiculo()
    {
        Coche coche = NuevoCoche();

        string texto = coche.ToString();

        Assert.StartsWith("[Coche] Seat León", texto, StringComparison.Ordinal);
        Assert.Contains("tracción Delantera", texto, StringComparison.Ordinal);
    }
}
