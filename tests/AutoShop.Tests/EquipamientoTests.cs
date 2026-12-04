using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 31: enum [Flags].
public class EquipamientoTests
{
    [Fact]
    public void Equipar_AcumulaYDesmontar_QuitaSoloLoIndicado()
    {
        Coche coche = new();
        coche.Equipar(Equipamiento.Navegador);
        coche.Equipar(Equipamiento.TechoSolar | Equipamiento.AireAcondicionado);
        coche.Desmontar(Equipamiento.TechoSolar);

        Assert.Equal(Equipamiento.Navegador | Equipamiento.AireAcondicionado, coche.Equipamiento);
    }

    [Fact]
    public void Desmontar_UnExtraQueNoTiene_NoCambiaNada()
    {
        Coche coche = new();
        coche.Equipar(Equipamiento.Navegador);
        coche.Desmontar(Equipamiento.TechoSolar);

        Assert.Equal(Equipamiento.Navegador, coche.Equipamiento);
    }

    [Fact]
    public void TieneTodo_ExigeElPackEntero_TieneAlguno_NoLoExige()
    {
        Equipamiento parcial = Equipamiento.AireAcondicionado | Equipamiento.ControlCrucero;

        Assert.False(parcial.TieneTodo(Equipamiento.PackConfort));
        Assert.True(parcial.TieneAlguno(Equipamiento.PackConfort));
        Assert.True((parcial | Equipamiento.AsientosCalefactables).TieneTodo(Equipamiento.PackConfort));
    }

    [Theory]
    [InlineData(Equipamiento.Ninguno, 0)]
    [InlineData(Equipamiento.PackTecnologia, 3)]
    [InlineData(Equipamiento.Todo, 8)]
    public void Cantidad_CuentaLosBits(Equipamiento equipamiento, int esperados) =>
        Assert.Equal(esperados, equipamiento.Cantidad);

    [Fact]
    public void Equipar_ConBitsInexistentes_Lanza() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Coche().Equipar((Equipamiento)256));

    [Fact]
    public void Extras_DevuelveSoloLosSueltos() =>
        Assert.Equal(
            [Equipamiento.AireAcondicionado, Equipamiento.AsientosCalefactables, Equipamiento.ControlCrucero],
            Equipamiento.PackConfort.Extras);

    [Fact]
    public void CadaExtraEsUnBitDistinto()
    {
        ushort[] valores = [.. Enum.GetValues<Equipamiento>().Select(e => (ushort)e).Where(v => System.Numerics.BitOperations.IsPow2(v))];
        Assert.Equal(8, valores.Length);
        Assert.Equal(valores.Length, valores.Distinct().Count());
    }
}
