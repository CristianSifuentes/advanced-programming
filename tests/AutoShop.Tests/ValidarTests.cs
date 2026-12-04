using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 17 · Tests unitarios con xUnit.
//
// Convenciones que siguen todos los tests de este proyecto:
//   - Una clase de tests por clase probada: ValidarTests prueba Validar.
//   - Nombre:  Metodo_Escenario_ResultadoEsperado  → si falla, el nombre ya dice qué se rompió.
//   - Estructura AAA: Arrange (preparar), Act (ejecutar), Assert (comprobar).
//
// xUnit frente al MSTest del artículo:
//   [TestClass] / [TestMethod]       → no hace falta atributo de clase; [Fact] marca el test
//   (sin equivalente simple)         → [Theory] + [InlineData]: el mismo test con varios datos
//   Assert.AreEqual(esperado, real)  → Assert.Equal(esperado, real)
//   [ExpectedException(typeof(X))]   → Assert.Throws<X>(() => ...)
public class ValidarTests
{
    [Fact]
    public void MayorQueCero_ConDecimalPositivo_DevuelveElMismoValor()
    {
        // Arrange
        decimal potencia = 150.5m;

        // Act
        decimal resultado = Validar.MayorQueCero(potencia, nameof(potencia));

        // Assert
        Assert.Equal(150.5m, resultado);
    }

    // [Theory]: un test con parámetros. Cada [InlineData] es un caso; el explorador de tests
    // los muestra por separado y, si falla uno, dice con qué datos.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MayorQueCero_ConEnteroNoPositivo_LanzaArgumentOutOfRange(int valor)
    {
        // Assert.Throws sustituye a [ExpectedException] del artículo. Es más preciso:
        //   - Solo cuenta la excepción si la lanza ESTA lambda (con [ExpectedException], una excepción
        //     en el Arrange también haría pasar el test, por la razón equivocada).
        //   - Devuelve la excepción, así que se pueden comprobar sus datos.
        ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => Validar.MayorQueCero(valor, "cilindrada"));

        Assert.Equal("cilindrada", ex.ParamName);
    }
}
