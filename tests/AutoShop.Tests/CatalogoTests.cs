using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 27: List<T> ordenada con BinarySearch + Insert.
public class CatalogoTests
{
    private static Oferta OfertaDe(string marca, decimal precio) =>
        new(new Coche(marca, "X", 180m, 4, 100m, "Gasolina", "Delantera"), precio);

    [Fact]
    public void Publicar_MantieneElOrdenPorPrecio()
    {
        Catalogo catalogo = new();
        foreach (decimal precio in new[] { 30m, 10m, 20m, 40m, 15m })
        {
            catalogo.Publicar(OfertaDe("A", precio));
        }

        Assert.Equal([10m, 15m, 20m, 30m, 40m], catalogo.Ofertas.Select(o => o.Precio));
    }

    [Fact]
    public void Publicar_DevuelveLaPosicionDeInsercion()
    {
        Catalogo catalogo = new();
        catalogo.Publicar(OfertaDe("A", 10m));
        catalogo.Publicar(OfertaDe("B", 30m));

        Assert.Equal(1, catalogo.Publicar(OfertaDe("C", 20m)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Publicar_PrecioNoPositivo_Lanza(decimal precio) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Catalogo().Publicar(OfertaDe("A", precio)));

    [Fact]
    public void RetirarSi_QuitaSoloLosQueCumplen()
    {
        Catalogo catalogo = new();
        catalogo.Publicar(OfertaDe("A", 10m));
        catalogo.Publicar(OfertaDe("B", 50m));
        catalogo.Publicar(OfertaDe("C", 60m));

        Assert.Equal(2, catalogo.RetirarSi(o => o.Precio > 20m));
        Assert.Equal(1, catalogo.Count);
    }

    [Fact]
    public void MasBaratas_ConMenosOfertasQueLasPedidas_NoLanza()
    {
        Catalogo catalogo = new();
        catalogo.Publicar(OfertaDe("A", 10m));

        Assert.Single(catalogo.MasBaratas(5));
    }

    [Fact]
    public void MasBarataDe_DevuelveLaPrimeraDeEsaMarcaONull()
    {
        Catalogo catalogo = new();
        catalogo.Publicar(OfertaDe("BMW", 40m));
        catalogo.Publicar(OfertaDe("BMW", 25m));

        Assert.Equal(25m, catalogo.MasBarataDe("bmw")?.Precio);
        Assert.Null(catalogo.MasBarataDe("Seat"));
    }

    [Fact]
    public void Ofertas_NoSePuedeConvertirEnList()
    {
        Assert.IsNotType<List<Oferta>>(new Catalogo().Ofertas);
    }
}
