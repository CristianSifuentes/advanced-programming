using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 34: propiedades con 'field'.
public class FieldKeywordTests
{
    private static Moto NuevaMoto() => new("Suzuki", "SV650", 210m, 2, 76m, "Gasolina", 645);

    [Theory]
    [InlineData(0)]
    [InlineData(-125)]
    public void Cilindrada_ElSetterValida(int cilindrada)
    {
        Moto moto = NuevaMoto();

        ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => moto.Cilindrada = cilindrada);

        Assert.Equal(nameof(Moto.Cilindrada), ex.ParamName);
        Assert.Equal(645, moto.Cilindrada);
    }

    [Fact]
    public void Cilindrada_ValorValido_SeGuarda()
    {
        Moto moto = NuevaMoto();
        moto.Cilindrada = 690;
        Assert.Equal(690, moto.Cilindrada);
    }

    [Fact]
    public void BajarLaMaxima_RecortaLaActual()
    {
        Coche coche = new("A", "B", 200m, 4, 100m, "Gasolina", "Delantera") { VelocidadActual = 180m };

        coche.VelocidadMaxima = 120m;

        Assert.Equal(120m, coche.VelocidadActual);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(90, 90)]
    [InlineData(500, 200)]
    public void VelocidadActual_SeAcotaEntreCeroYLaMaxima(decimal pedida, decimal esperada)
    {
        Coche coche = new("A", "B", 200m, 4, 100m, "Gasolina", "Delantera") { VelocidadActual = pedida };
        Assert.Equal(esperada, coche.VelocidadActual);
    }

    [Fact]
    public void Neumaticos_SeCreaUnaVezYSeReutiliza()
    {
        Coche coche = new();
        Assert.Same(coche.Neumaticos, coche.Neumaticos);
    }
}
