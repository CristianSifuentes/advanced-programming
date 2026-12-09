using System.Globalization;
using AutoShop.Store;
using AutoShop.Store.Extensions;

namespace AutoShop.Tests;

// Tests añadidos tras mirar el informe de cobertura: estas clases tenían 0 % de líneas probadas.
public class ExtensionesTests
{
    [Theory]
    [InlineData("ducati", "Ducati")]
    [InlineData("", "")]
    [InlineData("a", "A")]
    public void PrimeraMayuscula_PoneEnMayusculaSoloLaPrimeraLetra(string texto, string esperado)
    {
        Assert.Equal(esperado, texto.PrimeraMayuscula());
    }

    [Fact]
    public void PrimeraMayuscula_SobreNull_NoLanza()
    {
        string? nada = null;

        // Es una llamada estática (lección 9): no hay NullReferenceException por llamar "sobre" null.
        Assert.Null(nada!.PrimeraMayuscula());
    }

    [Fact]
    public void MasRapido_DevuelveElDeMayorVelocidadMaxima_ONullSiNoHayNinguno()
    {
        Coche lento = new("Fiat", "Panda", 150m, 4, 70m, "Gasolina", "Delantera");
        Coche rapido = new("Porsche", "911", 300m, 4, 450m, "Gasolina", "Trasera");

        Assert.Same(rapido, new List<Vehiculo> { lento, rapido }.MasRapido());
        Assert.Null(new List<Vehiculo>().MasRapido());
    }

    [Fact]
    public void PropiedadesDeExtension_DeCamion()
    {
        Camion camion = new("Volvo", "FH", 110m, 500m, "Diésel", 20000m, 3);

        camion.Cargar(5000m);

        Assert.Equal(25m, camion.PorcentajeCarga);
        Assert.False(camion.EstaLleno);
    }
}

public class PiezaTests
{
    [Fact]
    public void Cuadrado_AreaYPerimetro()
    {
        IPieza pieza = new Cuadrado(3m);

        Assert.Equal(9m, pieza.Area());
        Assert.Equal(12m, pieza.Perimetro());
    }

    [Fact]
    public void Rectangulo_Describir_UsaElCodigoComunDeLaClaseAbstracta()
    {
        Rectangulo rectangulo = new(4m, 2.5m);

        Assert.Equal("Rectángulo -> Área: 10.0, Perímetro: 13.0", rectangulo.Describir(CultureInfo.InvariantCulture));
        Assert.Equal("Rectángulo -> Área: 10,0, Perímetro: 13,0", rectangulo.Describir(CultureInfo.GetCultureInfo("es-ES")));
    }

    [Fact]
    public void Pieza_ConMedidaNoPositiva_Lanza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rectangulo(4m, 0m));
    }
}

public class LinqExtensionsTests
{
    [Fact]
    public void Filtro_EsDiferido_NoEvaluaHastaRecorrer()
    {
        int evaluaciones = 0;
        int[] numeros = [1, 2, 3, 4];

        IEnumerable<int> pares = numeros.Filtro(n => { evaluaciones++; return n % 2 == 0; });

        Assert.Equal(0, evaluaciones);
        Assert.Equal([2, 4], pares);
        Assert.Equal(4, evaluaciones);
    }

    [Fact]
    public void Filtro_ConOrigenNull_LanzaAlLlamar_NoAlRecorrer()
    {
        IEnumerable<int>? nada = null;

        // Gracias a separar la validación del bloque con yield, el error salta en la llamada.
        Assert.Throws<ArgumentNullException>(() => nada!.Filtro(n => n > 0));
    }

    [Fact]
    public void MasRapidosQue_FiltraYOrdenaDeMayorAMenor()
    {
        List<Coche> coches =
        [
            new("Fiat", "Panda", 150m, 4, 70m, "Gasolina", "Delantera"),
            new("Porsche", "911", 300m, 4, 450m, "Gasolina", "Trasera"),
            new("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"),
        ];

        IEnumerable<string> marcas = coches.MasRapidosQue(200m).Select(c => c.Marca);

        Assert.Equal(["Porsche", "BMW"], marcas);
    }
}

public class TuplasTests
{
    [Fact]
    public void RangoVelocidades_DevuelveMinimaYMaxima()
    {
        List<Vehiculo> flota =
        [
            new Coche("Fiat", "Panda", 150m, 4, 70m, "Gasolina", "Delantera"),
            new Coche("Porsche", "911", 300m, 4, 450m, "Gasolina", "Trasera"),
        ];

        (decimal minima, decimal maxima) = flota.RangoVelocidades();

        Assert.Equal((150m, 300m), (minima, maxima));   // == entre tuplas: elemento a elemento
    }

    [Fact]
    public void RangoVelocidades_SinVehiculos_DevuelveCeros()
    {
        Assert.Equal((0m, 0m), new List<Vehiculo>().RangoVelocidades());
    }

    [Theory]
    [InlineData("Eléctrico", 0)]
    [InlineData("Gasolina", 2.5)]
    public void TarifaHora_Coche_DependeDelCombustible(string combustible, double esperado)
    {
        Coche coche = new("Kia", "Niro", 170m, 4, 141m, combustible, "Delantera");

        Assert.Equal((decimal)esperado, Parking.TarifaHora(coche));
    }

    [Fact]
    public void Deconstruct_DeTresValores()
    {
        (string marca, string modelo, decimal maxima) = new Coche("Fiat", "Panda", 150m, 4, 70m, "Gasolina", "Delantera");

        Assert.Equal(("Fiat", "Panda", 150m), (marca, modelo, maxima));
    }
}
