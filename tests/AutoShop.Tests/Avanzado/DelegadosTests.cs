using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using Moq;

namespace AutoShop.Tests.Avanzado;

// Avanzado 01 · Delegados: reglas de inspección, multicast y ServicioInspeccion con un Inspector.
public class DelegadosTests
{
    private static Coche CocheConRuedaGastada()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        coche.CambiarNeumatico(0, new Neumatico(1.6m, 85));
        return coche;
    }

    [Fact]
    public void Regla_EsUnMetodoEstatico_SinTarget()
    {
        ReglaInspeccion regla = ReglasInspeccion.NeumaticosGastados;

        Assert.Null(regla.Target);
        Assert.NotNull(regla(CocheConRuedaGastada()));
    }

    [Fact]
    public void Regla_DeInstancia_GuardaElObjetoEnTarget()
    {
        LimiteVelocidad limite = new(50m);
        ReglaInspeccion regla = limite.Revisar;
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera") { VelocidadActual = 80m };

        Assert.Same(limite, regla.Target);
        Assert.Contains("80", regla(coche), StringComparison.Ordinal);
    }

    [Fact]
    public void Multicast_InvocadoDirectamente_DevuelveSoloElUltimoResultado()
    {
        Inspector inspector = new([ReglasInspeccion.NeumaticosGastados, ReglasInspeccion.CamionAlLimite]);

        // La primera regla detecta el defecto, pero la última (que no aplica a coches) devuelve null y gana.
        Assert.Null(inspector.RevisarSoloUltima(CocheConRuedaGastada()));
    }

    [Fact]
    public void Revisar_RecorreLaListaDeInvocacion_YRecogeTodosLosDefectos()
    {
        Inspector inspector = new(ReglasInspeccion.Basicas);

        IReadOnlyList<string> defectos = inspector.Revisar(CocheConRuedaGastada());

        Assert.Equal(2, defectos.Count);   // desgaste y presión baja
    }

    [Fact]
    public void Revisar_SinReglas_DevuelveListaVacia() =>
        Assert.Empty(new Inspector().Revisar(CocheConRuedaGastada()));

    [Fact]
    public void Quitar_UnaReglaAusente_NoFallaYDevuelveFalse()
    {
        Inspector inspector = new([ReglasInspeccion.PresionBaja]);

        Assert.True(inspector.Quitar(ReglasInspeccion.PresionBaja));
        Assert.False(inspector.Quitar(ReglasInspeccion.PresionBaja));
        Assert.Equal(0, inspector.TotalReglas);
    }

    [Fact]
    public void Delegados_SonInmutables_SumarCreaUnoNuevo()
    {
        ReglaInspeccion original = ReglasInspeccion.NeumaticosGastados;
        ReglaInspeccion copia = original;

        original += ReglasInspeccion.PresionBaja;

        Assert.Single(copia.GetInvocationList());
        Assert.Equal(2, original.GetInvocationList().Length);
    }

    [Fact]
    public void CamionAlLimite_DetectaCargaPorEncimaDelNoventaPorCiento()
    {
        Camion camion = new("Volvo", "FH", 120m, 500m, "Diésel", 10_000m, 3);
        camion.Cargar(9_500m);

        Assert.NotNull(ReglasInspeccion.CamionAlLimite(camion));
    }

    [Fact]
    public async Task ServicioInspeccion_ConInspector_UsaLosDefectosDeLasReglas()
    {
        Mock<IRepositorioVehiculos> repositorio = new();
        Mock<INotificador> notificador = new();
        repositorio.Setup(r => r.BuscarAsync("1234 BCD", It.IsAny<CancellationToken>())).ReturnsAsync(CocheConRuedaGastada());
        ServicioInspeccion servicio = new(repositorio.Object, notificador.Object, TimeProvider.System);

        InformeInspeccion informe = await servicio.InspeccionarAsync("1234-bcd", new Inspector(ReglasInspeccion.Basicas), "dueno@example.com");

        Assert.False(informe.Aprobado);
        Assert.Equal(2, informe.Defectos.Count);
        notificador.Verify(n => n.EnviarAsync("dueno@example.com", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
