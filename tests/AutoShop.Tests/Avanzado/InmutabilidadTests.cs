using AutoShop.Store;
using AutoShop.Store.Presupuestos;

namespace AutoShop.Tests.Avanzado;

// Avanzado 08 · Presupuesto inmutable, foto de la orden y copia defensiva del informe.
public class InmutabilidadTests
{
    private static Presupuesto Vacio() => new() { Vehiculo = "Seat León" };

    [Fact]
    public void ConLinea_DevuelveOtroPresupuesto_YNoTocaElOriginal()
    {
        Presupuesto original = Vacio();

        Presupuesto nuevo = original.ConLinea("Aceite", 27.5m);

        Assert.Empty(original.Lineas);
        Assert.Single(nuevo.Lineas);
        Assert.NotSame(original, nuevo);
    }

    [Fact]
    public void Total_AplicaElDescuentoYRedondea()
    {
        Presupuesto presupuesto = Vacio().ConLinea("Aceite", 27.5m).ConLinea("Frenos", 82.5m).ConDescuento(0.15m);

        Assert.Equal(110m, presupuesto.Subtotal);
        Assert.Equal(93.50m, presupuesto.Total);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(0.51)]
    public void Descuento_FueraDeRango_LanzaTambienEnUnWith(double descuento)
    {
        Presupuesto presupuesto = Vacio();

        Assert.Throws<ArgumentOutOfRangeException>(() => presupuesto with { Descuento = (decimal)descuento });
    }

    [Fact]
    public void SinLinea_QuitaPorConceptoSinDistinguirMayusculas()
    {
        Presupuesto presupuesto = Vacio().ConLinea("Aceite", 10m).ConLinea("Frenos", 20m);

        Assert.Equal(["Frenos"], presupuesto.SinLinea("aceite").Lineas.Select(l => l.Concepto));
    }

    [Fact]
    public void Presupuestar_EsUnaFotoQueNoCambiaConLaOrden()
    {
        OrdenTrabajo orden = new(new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937));
        orden.Agregar(new TareaTaller("Revisión", 2m));

        Presupuesto presupuesto = orden.Presupuestar();
        orden.Agregar(new TareaTaller("Cadena", 1m));
        orden.Quitar("Revisión");

        LineaPresupuesto linea = Assert.Single(presupuesto.Lineas);
        Assert.Equal(90m, linea.Importe);   // 2 h × 45 €/h (tarifa de moto)
        Assert.Equal("Ducati Monster", presupuesto.Vehiculo);
    }

    [Fact]
    public void TarifasTaller_BuscaSinDistinguirMayusculas() =>
        Assert.Equal(80m, TarifasTaller.PrecioHora["camión"]);

    [Fact]
    public void InformeInspeccion_NoCambiaSiSeModificaLaListaOriginal()
    {
        List<string> defectos = ["Luces"];
        InformeInspeccion informe = new("1234 BCD", false, DateTimeOffset.UnixEpoch, null, defectos);

        defectos.Add("Frenos");

        Assert.Equal(["Luces"], informe.Defectos);
    }
}
