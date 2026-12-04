using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 26: deshacer/rehacer con dos pilas.
public class OrdenTrabajoTests
{
    private static readonly TareaTaller Frenos = new("Frenos", 1.5m);
    private static readonly TareaTaller Aceite = new("Aceite", 0.5m);
    private static readonly TareaTaller Ruedas = new("Ruedas", 1m);

    private static OrdenTrabajo NuevaOrden() => new(new Coche());

    [Fact]
    public void Deshacer_EsLifo_DeshaceLoMasReciente()
    {
        OrdenTrabajo orden = NuevaOrden();
        orden.Agregar(Frenos);
        orden.Agregar(Aceite);

        Assert.True(orden.Deshacer());

        Assert.Equal([Frenos], orden.Tareas);
    }

    [Fact]
    public void DeshacerUnQuitar_DevuelveLaTareaASuPosicion()
    {
        OrdenTrabajo orden = NuevaOrden();
        orden.Agregar(Frenos);
        orden.Agregar(Aceite);
        orden.Agregar(Ruedas);
        orden.Quitar("aceite");

        orden.Deshacer();

        Assert.Equal([Frenos, Aceite, Ruedas], orden.Tareas);
    }

    [Fact]
    public void Rehacer_VuelveAAplicarLoDeshecho()
    {
        OrdenTrabajo orden = NuevaOrden();
        orden.Agregar(Frenos);
        orden.Deshacer();

        Assert.True(orden.Rehacer());
        Assert.Equal(1.5m, orden.HorasTotales);
    }

    [Fact]
    public void UnCambioNuevo_VaciaLaPilaDeRehacer()
    {
        OrdenTrabajo orden = NuevaOrden();
        orden.Agregar(Frenos);
        orden.Deshacer();
        orden.Agregar(Aceite);

        Assert.False(orden.PuedeRehacer);
        Assert.False(orden.Rehacer());
    }

    [Fact]
    public void PilasVacias_NoLanzan()
    {
        OrdenTrabajo orden = NuevaOrden();
        Assert.False(orden.Deshacer());
        Assert.False(orden.Rehacer());
        Assert.Null(orden.SiguienteADeshacer);
        Assert.False(orden.Quitar("No existe"));
    }

    [Fact]
    public void Historial_VaDeLaCimaAlFondo()
    {
        OrdenTrabajo orden = NuevaOrden();
        orden.Agregar(Frenos);
        orden.Agregar(Aceite);

        Assert.Equal(["Agregar Aceite", "Agregar Frenos"], orden.Historial);
    }
}
