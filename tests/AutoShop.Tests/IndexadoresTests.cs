using AutoShop.Store;

namespace AutoShop.Tests;

public class ParkingTests
{
    private static Moto NuevaMoto() => new("Vespa", "GTS", 125m, 2, 23m, "Gasolina", 278);

    [Fact]
    public void IndexadorPorCodigo_YPorPlantaYPlaza_SonLaMismaPlaza()
    {
        Parking parking = new("Test", 2, 5);
        Moto moto = NuevaMoto();

        parking["P2-05"] = moto;

        Assert.Same(moto, parking[2, 5]);
    }

    [Fact]
    public void Indexador_PlazaOcupada_Lanza()
    {
        Parking parking = new("Test", 1, 1);
        parking[1, 1] = NuevaMoto();

        Assert.Throws<InvalidOperationException>(() => parking[1, 1] = NuevaMoto());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 1)]
    [InlineData(1, 6)]
    public void Indexador_FueraDeRango_Lanza(int planta, int plaza)
    {
        Parking parking = new("Test", 2, 5);

        Assert.Throws<ArgumentOutOfRangeException>(() => parking[planta, plaza]);
    }

    [Theory]
    [InlineData("P2")]
    [InlineData("PX-01")]
    [InlineData("P1-")]
    public void IndexadorPorCodigo_FormatoInvalido_LanzaFormatException(string codigo)
    {
        Parking parking = new("Test", 2, 5);

        Assert.Throws<FormatException>(() => parking[codigo]);
    }
}

public class RegistroInspeccionTests
{
    [Fact]
    public void Observaciones_EsUnaVistaDeSoloLecturaEnVivo()
    {
        RegistroInspeccion registro = new();
        IReadOnlyList<string> vista = registro.Observaciones;

        registro.Agregar("Frenos");

        Assert.Single(vista);                                      // la vista ve el cambio
        Assert.IsNotType<List<string>>(vista);                     // no se puede hacer cast a la lista
        Assert.Throws<NotSupportedException>(() => ((ICollection<string>)vista).Add("x"));
    }

    [Fact]
    public void IndexYRange_FuncionanPorCountYSlice()
    {
        RegistroInspeccion registro = new();
        registro.Agregar("A");
        registro.Agregar("B");
        registro.Agregar("C");

        Assert.Equal("C", registro[^1]);
        Assert.Equal(["B", "C"], registro[1..]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Agregar_Vacia_Lanza(string observacion)
    {
        RegistroInspeccion registro = new();

        Assert.Throws<ArgumentException>(() => registro.Agregar(observacion));
    }

    [Fact]
    public void BuscarIndice_SinCoincidencias_DevuelveNull()
    {
        RegistroInspeccion registro = new();
        registro.Agregar("Aceite cambiado");

        Assert.Equal(0, registro.BuscarIndice("aceite"));
        Assert.Null(registro.BuscarIndice("frenos"));
    }
}

public class ConcesionarioTests
{
    [Fact]
    public void CodigoInterno_EsVisibleDesdeLosTestsPorInternalsVisibleTo()
    {
        Concesionario concesionario = new("Centro", 0.15m);

        // internal: desde AutoShop.App esto no compila (lección 3); desde AutoShop.Tests sí.
        Assert.Equal("CON-CENTRO", concesionario.CodigoInterno);
    }

    // ⚠️ Trampa encontrada al escribir este test: [InlineData(0.01, 0.01)] con parámetros decimal.
    // Un atributo no admite decimal; 0.01 viaja como DOUBLE y xUnit lo convierte a decimal al ejecutar:
    // llega 0,0100000000000000002081668171, no 0,01, y el test falla por un error de representación.
    // Solución: TheoryData<...>, que es código C# normal y sí admite literales decimal (0.01m).
    public static TheoryData<decimal, decimal> Precios => new()
    {
        { 10000m, 11500m },
        { 0.01m, 0.01m },     // 0,0115 redondeado a 2 decimales → 0,01
        { 99.99m, 114.99m },  // 114,9885 → 114,99
    };

    [Theory]
    [MemberData(nameof(Precios))]
    public void PrecioVenta_AplicaElMargenYRedondea(decimal coste, decimal esperado)
    {
        Concesionario concesionario = new("Centro", 0.15m);

        Assert.Equal(esperado, concesionario.PrecioVenta(coste));
    }
}
