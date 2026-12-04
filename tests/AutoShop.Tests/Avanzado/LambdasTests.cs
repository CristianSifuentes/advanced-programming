using System.Linq.Expressions;
using AutoShop.Store;
using AutoShop.Store.Busqueda;

namespace AutoShop.Tests.Avanzado;

// Avanzado 03 · FiltroOfertas (lambdas como árboles de expresión) y closures.
public class LambdasTests
{
    private static Catalogo CatalogoDePrueba()
    {
        Catalogo catalogo = new();
        catalogo.Publicar(new Oferta(new Coche("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"), 89_000m));
        catalogo.Publicar(new Oferta(new Coche("BMW", "Serie 1", 220m, 4, 140m, "Diésel", "Trasera"), 32_000m));
        catalogo.Publicar(new Oferta(new Moto("BMW", "R 1250 GS", 220m, 2, 136m, "Gasolina", 1254), 21_000m));
        catalogo.Publicar(new Oferta(new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"), 27_000m));
        return catalogo;
    }

    [Fact]
    public void Buscar_SinCondiciones_DevuelveTodoOrdenadoPorPrecio()
    {
        IReadOnlyList<Oferta> todas = CatalogoDePrueba().Buscar(new FiltroOfertas());

        Assert.Equal([21_000m, 27_000m, 32_000m, 89_000m], todas.Select(o => o.Precio));
    }

    [Fact]
    public void Buscar_CombinaTodasLasCondicionesConY()
    {
        FiltroOfertas filtro = new FiltroOfertas().DeMarca("bmw").DelTipo<Coche>().PrecioMaximo(50_000m);

        Oferta unica = Assert.Single(CatalogoDePrueba().Buscar(filtro));

        Assert.Equal("Serie 1", unica.Vehiculo.Modelo);
    }

    [Fact]
    public void Donde_AceptaCualquierLambda()
    {
        FiltroOfertas filtro = new FiltroOfertas().Donde(o => o.Vehiculo.NumeroRuedas == 2);

        Assert.Equal("R 1250 GS", Assert.Single(CatalogoDePrueba().Buscar(filtro)).Vehiculo.Modelo);
    }

    [Fact]
    public void ComoExpresion_EsUnSoloArbolConUnParametro()
    {
        Expression<Func<Oferta, bool>> arbol = new FiltroOfertas().DeMarca("BMW").PrecioMaximo(1m).ComoExpresion();

        Assert.Single(arbol.Parameters);
        Assert.Equal(ExpressionType.AndAlso, arbol.Body.NodeType);
    }

    [Fact]
    public void Filtro_SePuedeAmpliarDespuesDeUsarlo()
    {
        Catalogo catalogo = CatalogoDePrueba();
        FiltroOfertas filtro = new FiltroOfertas().DeMarca("BMW");
        Assert.Equal(3, catalogo.Buscar(filtro).Count);

        filtro.PrecioMaximo(25_000m);   // invalida el delegado compilado en caché

        Assert.Single(catalogo.Buscar(filtro));
    }

    [Fact]
    public void Closure_LeeLaVariableAlEjecutarse()
    {
        decimal tarifa = 40m;
        Func<decimal, decimal> manoDeObra = horas => horas * tarifa;
        tarifa = 55m;

        Assert.Equal(110m, manoDeObra(2m));
    }

    [Fact]
    public void PrecioMaximo_NoPositivo_Lanza() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FiltroOfertas().PrecioMaximo(0m));
}
