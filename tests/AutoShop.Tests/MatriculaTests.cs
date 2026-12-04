using AutoShop.Store;

namespace AutoShop.Tests;

public class MatriculaTests
{
    [Fact]
    public void ConversionExplicita_DesdeTextoValido_Normaliza()
    {
        Matricula m = (Matricula)"4821-fgh";

        Assert.Equal("4821 FGH", m.Valor);
    }

    [Fact]
    public void ConversionExplicita_DesdeTextoInvalido_LanzaFormatException()
    {
        Assert.Throws<FormatException>(() => (Matricula)"hola");
    }

    [Fact]
    public void ConversionImplicita_AString()
    {
        string texto = Matricula.Parse("4821FGH");

        Assert.Equal("4821 FGH", texto);
    }

    [Fact]
    public void Igualdad_PorValor()
    {
        Assert.Equal(Matricula.Parse("4821FGH"), Matricula.Parse("4821-fgh"));
    }

    [Fact]
    public void TryParse_Null_DevuelveFalse()
    {
        Assert.False(Matricula.TryParse(null, null, out Matricula m));
        Assert.Equal(default, m);
    }

    [Fact]
    public void Resultado_ConversionImplicitaDesdeElValor_EsOk()
    {
        Resultado<int> resultado = 7;

        Assert.True(resultado.Exito);
        Assert.Equal(7, resultado.Valor);
    }
}
