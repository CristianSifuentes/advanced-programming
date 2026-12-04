using AutoShop.Store;
using Moq;

namespace AutoShop.Tests;

// Lección 24: comprobar null en operadores, parámetros y búsquedas.
public class NulosTests
{
    [Fact]
    public void Cliente_IgualdadPorNif_NormalizaEspaciosYMayusculas()
    {
        Cliente a = new("12345678Z", "Lucía");
        Cliente b = new(" 12345678z ", "Lucía P.");

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Cliente_OperadorIgualdad_ToleraNullEnLosDosLados()
    {
        Cliente a = new("12345678Z", "Lucía");
        Cliente? nulo = null;

        Assert.False(a == nulo);
        Assert.False(nulo == a);
        Assert.True(nulo == null);
        Assert.True(a != nulo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cliente_SinNif_Lanza(string? nif)
    {
        ArgumentException ex = Assert.ThrowsAny<ArgumentException>(() => new Cliente(nif!, "Ana"));
        Assert.Equal("nif", ex.ParamName);
        // null → ArgumentNullException (que hereda de ArgumentException); vacío → ArgumentException.
        Assert.Equal(nif is null, ex is ArgumentNullException);
    }

    [Fact]
    public void ServicioInspeccion_ConDependenciaNull_LanzaConElNombre()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new ServicioInspeccion(Mock.Of<IRepositorioVehiculos>(), null!, TimeProvider.System));
        Assert.Equal("notificador", ex.ParamName);
    }

    [Fact]
    public void TryBuscar_DevuelveElVehiculoSoloSiExiste()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        Coche coche = new("Mazda", "MX-5", 220m, 4, 184m, "Gasolina", "Trasera");
        repositorio.Registrar("2468 BCD", coche);

        Assert.True(repositorio.TryBuscar("2468 BCD", out VehiculoMotorizado? encontrado));
        Assert.Same(coche, encontrado);
        Assert.False(repositorio.TryBuscar("1357 BCD", out VehiculoMotorizado? ninguno));
        Assert.Null(ninguno);
    }

    [Fact]
    public void Propietario_PorDefectoEsNull()
    {
        Coche coche = new();
        Assert.Null(coche.Propietario);
        Assert.Equal("(sin dueño)", coche.Propietario?.Nombre ?? "(sin dueño)");
    }
}
