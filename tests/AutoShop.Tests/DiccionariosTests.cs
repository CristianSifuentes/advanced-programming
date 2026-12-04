using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 28: diccionarios (Almacen y repositorio con clave Matricula).
public class DiccionariosTests
{
    [Fact]
    public void Almacen_EntradaAcumulaSinDistinguirMayusculas()
    {
        Almacen almacen = new();
        almacen.Entrada("PF-123", 2);
        Assert.Equal(5, almacen.Entrada("pf-123", 3));
        Assert.Equal(1, almacen.Referencias);
    }

    [Fact]
    public void Almacen_SalidaHastaCero_QuitaLaReferencia()
    {
        Almacen almacen = new();
        almacen.Entrada("FA-900", 3);

        Resultado<int> r = almacen.Salida("FA-900", 3);

        Assert.True(r.Exito);
        Assert.Equal(0, r.Valor);
        Assert.False(almacen.Stock.ContainsKey("FA-900"));
    }

    [Theory]
    [InlineData("XX-000", 1)]
    [InlineData("FA-900", 10)]
    public void Almacen_SalidaImposible_DevuelveErrorSinTocarElStock(string referencia, int unidades)
    {
        Almacen almacen = new();
        almacen.Entrada("FA-900", 3);

        Assert.False(almacen.Salida(referencia, unidades).Exito);
        Assert.Equal(3, almacen.Unidades("FA-900"));
    }

    [Fact]
    public void Almacen_UnidadesDeReferenciaDesconocida_EsCero() =>
        Assert.Equal(0, new Almacen().Unidades("NO-EXISTE"));

    [Theory]
    [InlineData("1234bcd")]
    [InlineData("1234-BCD")]
    [InlineData("1234 Bcd")]
    public void Repositorio_EncuentraCualquierFormaDeEscribirLaMatricula(string busqueda)
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        Coche coche = new();
        repositorio.Registrar("1234 BCD", coche);

        Assert.Same(coche, repositorio.Buscar(busqueda));
    }

    [Fact]
    public void Repositorio_RegistrarDosVeces_Sustituye()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        Coche segundo = new();
        repositorio.Registrar("1234 BCD", new Coche());
        repositorio.Registrar("1234-bcd", segundo);

        Assert.Equal(1, repositorio.Count);
        Assert.Same(segundo, repositorio.Buscar("1234 BCD"));
    }

    [Fact]
    public void Repositorio_BuscarMatriculaInvalida_DevuelveNull() =>
        Assert.Null(new RepositorioVehiculosEnMemoria().Buscar("hola"));
}
