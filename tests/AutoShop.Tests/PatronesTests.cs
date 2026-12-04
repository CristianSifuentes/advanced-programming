using AutoShop.Store;

namespace AutoShop.Tests;

// Las expresiones regulares son un sitio perfecto para tests con [Theory]: muchos casos
// límite que es fácil olvidar (anclas, mayúsculas, saltos de línea, alfabetos...).
public class PatronesTests
{
    [Theory]
    [InlineData("1234 BCD", true)]
    [InlineData("1234-BCD", true)]
    [InlineData("1234bcd", true)]
    [InlineData("1234 ABC", false)]     // vocal
    [InlineData("1234 QRS", false)]     // Q excluida
    [InlineData("123 BCD", false)]
    [InlineData("12345 BCD", false)]
    [InlineData("1234 BCD\n", false)]   // \z, no $
    [InlineData("x1234 BCD", false)]    // ancla ^
    [InlineData("١٢٣٤ BCD", false)]     // cifras árabes: [0-9], no \d
    public void EsMatricula(string texto, bool esperado)
    {
        Assert.Equal(esperado, Patrones.EsMatricula(texto));
    }

    [Theory]
    [InlineData("1234-bcd", "1234 BCD")]
    [InlineData("1234BCD", "1234 BCD")]
    [InlineData("nada", null)]
    public void NormalizarMatricula(string texto, string? esperado)
    {
        Assert.Equal(esperado, Patrones.NormalizarMatricula(texto));
    }

    [Fact]
    public void AnonimizarMatriculas_TapaLasCifrasDeTodas()
    {
        string resultado = Patrones.AnonimizarMatriculas("Entran 4821 FGH y 7310-KLM; el pedido 123456 no se toca");

        Assert.Equal("Entran **** FGH y **** KLM; el pedido 123456 no se toca", resultado);
    }

    [Theory]
    [InlineData("WVWZZZ1JZXW000001", true)]
    [InlineData("WVWZZZ1JZXO000001", false)]   // O
    [InlineData("WVWZZZ1JZXW00000", false)]    // 16 caracteres
    public void Bastidor(string texto, bool esperado)
    {
        Assert.Equal(esperado, Patrones.Bastidor().IsMatch(texto));
    }
}
