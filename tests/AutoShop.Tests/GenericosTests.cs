using AutoShop.Store;

namespace AutoShop.Tests;

public class ResultadoTests
{
    [Fact]
    public void Ok_TieneValorYNingunError()
    {
        Resultado<int> resultado = Resultado<int>.Ok(42);

        Assert.True(resultado.Exito);
        Assert.Equal(42, resultado.Valor);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Error_NoTieneValorYGuardaLosMensajes()
    {
        Resultado<Moto> resultado = Resultado<Moto>.Error("uno", "dos");

        Assert.False(resultado.Exito);
        Assert.Null(resultado.Valor);
        Assert.Equal(["uno", "dos"], resultado.Errores);
    }
}

public class GarajeTests
{
    private static Moto NuevaMoto(string marca) => new(marca, "Modelo", 180m, 2, 50m, "Gasolina", 500);

    [Fact]
    public void Aparcar_ConPlazaLibre_DevuelveOkConElVehiculo()
    {
        Garaje<Moto> garaje = new("Test", 1);
        Moto moto = NuevaMoto("Honda");

        Resultado<Moto> resultado = garaje.Aparcar(moto);

        Assert.True(resultado.Exito);
        Assert.Same(moto, resultado.Valor);   // Same: el MISMO objeto (referencia), no uno igual
        Assert.Equal(1, garaje.Ocupadas);
    }

    [Fact]
    public void Aparcar_Lleno_DevuelveError()
    {
        Garaje<Moto> garaje = new("Test", 1);
        garaje.Aparcar(NuevaMoto("Honda"));

        Resultado<Moto> resultado = garaje.Aparcar(NuevaMoto("Yamaha"));

        Assert.False(resultado.Exito);
        Assert.Contains("lleno", resultado.Errores[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Aparcar_ConMotorEncendido_DevuelveError()
    {
        Garaje<Moto> garaje = new("Test", 2);
        Moto moto = NuevaMoto("KTM");
        moto.Arrancar();

        Resultado<Moto> resultado = garaje.Aparcar(moto);

        Assert.False(resultado.Exito);
        Assert.Equal(0, garaje.Ocupadas);
    }
}
