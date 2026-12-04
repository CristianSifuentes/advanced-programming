using AutoShop.Store;

namespace AutoShop.Tests;

// Tests de Camion: reglas de negocio y excepciones propias (lección 12).
public class CamionTests
{
    private static Camion NuevoCamion(int ejes = 3) => new("MAN", "TGX", 110m, 540m, "Diésel", 10000m, ejes);

    [Theory]
    [InlineData(2, 6)]    // 2 delanteras + 4 de un eje trasero
    [InlineData(3, 10)]
    [InlineData(5, 18)]
    public void Constructor_SegunLosEjes_CalculaLasRuedas(int ejes, int ruedasEsperadas)
    {
        Camion camion = NuevoCamion(ejes);

        Assert.Equal(ruedasEsperadas, camion.NumeroRuedas);
    }

    [Fact]
    public void Constructor_ConMenosDeDosEjes_Lanza()
    {
        ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => NuevoCamion(ejes: 1));

        Assert.Equal("numeroEjes", ex.ParamName);
    }

    [Fact]
    public void Cargar_DentroDeLaCapacidad_SumaLaCarga()
    {
        Camion camion = NuevoCamion();

        camion.Cargar(4000m);
        camion.Cargar(2500m);

        Assert.Equal(6500m, camion.CargaActual);
    }

    [Fact]
    public void Cargar_PorEncimaDeLaCapacidad_LanzaCargaExcedidaConLosDatos()
    {
        Camion camion = NuevoCamion();
        camion.Cargar(9800m);

        CargaExcedidaException ex = Assert.Throws<CargaExcedidaException>(() => camion.Cargar(300m));

        // Lo bueno de una excepción con datos: el test comprueba números, no el texto del mensaje.
        Assert.Equal(300m, ex.KilosSolicitados);
        Assert.Equal(100m, ex.Exceso);
        Assert.Equal(9800m, camion.CargaActual);   // y la carga no ha cambiado
    }

    [Fact]
    public void Cargar_Excedido_EsUnaAutoShopException()
    {
        Camion camion = NuevoCamion();

        // Throws exige el tipo EXACTO; ThrowsAny acepta también derivados.
        Assert.ThrowsAny<AutoShopException>(() => camion.Cargar(50000m));
    }

    [Fact]
    public void TryCargar_SiNoCabe_DevuelveFalseSinCambiarLaCarga()
    {
        Camion camion = NuevoCamion();
        camion.Cargar(8000m);

        bool cargado = camion.TryCargar(5000m);

        Assert.False(cargado);
        Assert.Equal(8000m, camion.CargaActual);
    }

    [Fact]
    public void CargarDesdeAlbaran_TextoInvalido_EnvuelveLaFormatException()
    {
        Camion camion = NuevoCamion();

        AlbaranInvalidoException ex = Assert.Throws<AlbaranInvalidoException>(() => camion.CargarDesdeAlbaran("doce mil"));

        Assert.IsType<FormatException>(ex.InnerException);
        Assert.Equal("doce mil", ex.Texto);
    }

    [Fact]
    public void CargarDesdeAlbaran_QueNoCabe_NoSeConvierteEnAlbaranInvalido()
    {
        Camion camion = NuevoCamion();

        // El try de CargarDesdeAlbaran solo envuelve el Parse: un exceso de carga sale tal cual.
        Assert.Throws<CargaExcedidaException>(() => camion.CargarDesdeAlbaran("20000"));
    }
}
